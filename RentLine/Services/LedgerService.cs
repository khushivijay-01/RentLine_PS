using RentLine.EmailTemplates;
using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Repositories;
using RentLine.Services.Interfaces;

namespace RentLine.Services;

public sealed class LedgerService : ILedgerService
{
    private readonly ILedgerRepository _ledger;
    private readonly IStayRepository _stays;
    private readonly IBuildingRepository _buildings;
    private readonly IBuildingStaffRepository _staff;
    private readonly IUserRepository _users;
    private readonly IAuthService _auth;
    private readonly GuardAmountRule _guardAmountRule;
    private readonly StayAccessRule _stayAccessRule;
    private readonly LedgerValidator _validator;
    private readonly OldestOpenChargeAllocation _allocation;
    private readonly ILateFeeRule _lateFeeRule;
    private readonly RentRunPosting _rentRunPosting;
    private readonly PaymentPosting _paymentPosting;
    private readonly AdjustmentPosting _adjustmentPosting;
    private readonly DepositPosting _depositPosting;
    private readonly LateFeePosting _lateFeePosting;
    private readonly DepositAppliedPosting _depositAppliedPosting;
    private readonly NoticeSender _notices;
    private readonly NoticeDispatch _dispatch;
    private readonly IAuditLogRepository _audit;
    private readonly IClock _clock;

    public LedgerService(
        ILedgerRepository ledger,
        IStayRepository stays,
        IBuildingRepository buildings,
        IBuildingStaffRepository staff,
        IUserRepository users,
        IAuthService auth,
        GuardAmountRule guardAmountRule,
        StayAccessRule stayAccessRule,
        LedgerValidator validator,
        OldestOpenChargeAllocation allocation,
        ILateFeeRule lateFeeRule,
        RentRunPosting rentRunPosting,
        PaymentPosting paymentPosting,
        AdjustmentPosting adjustmentPosting,
        DepositPosting depositPosting,
        LateFeePosting lateFeePosting,
        DepositAppliedPosting depositAppliedPosting,
        NoticeSender notices,
        NoticeDispatch dispatch,
        IAuditLogRepository audit,
        IClock clock)
    {
        _ledger = ledger;
        _stays = stays;
        _buildings = buildings;
        _staff = staff;
        _users = users;
        _auth = auth;
        _guardAmountRule = guardAmountRule;
        _stayAccessRule = stayAccessRule;
        _validator = validator;
        _allocation = allocation;
        _lateFeeRule = lateFeeRule;
        _rentRunPosting = rentRunPosting;
        _paymentPosting = paymentPosting;
        _adjustmentPosting = adjustmentPosting;
        _depositPosting = depositPosting;
        _lateFeePosting = lateFeePosting;
        _depositAppliedPosting = depositAppliedPosting;
        _notices = notices;
        _dispatch = dispatch;
        _audit = audit;
        _clock = clock;
    }

    public LedgerResult Get()
    {
        var actor = _auth.GetCurrentUser();
        var refused = _guardAmountRule.Check(actor);
        if (refused != null) return LedgerResult.Fail(refused);
        if (actor!.RoleId == RoleIds.Tenant)
        {
            var building = _buildings.GetBuilding();
            var own = TenantStays(actor.Id).Select(stay => ToAccount(stay, building)).ToList();
            return LedgerResult.Success(own, own.SelectMany(stay => stay.Lines).ToList());
        }

        var staffRefused = RequireManagerAssignment(actor);
        if (staffRefused != null) return LedgerResult.Fail(staffRefused);
        var currentBuilding = _buildings.GetBuilding();
        var stays = (actor.RoleId == RoleIds.Owner ? _stays.GetAllStays() : _stays.GetCurrentStays())
            .Select(stay => ToAccount(stay, currentBuilding))
            .ToList();
        return LedgerResult.Success(stays, stays.SelectMany(stay => stay.Lines).ToList());
    }

    public StatementResult GetStatement(int? stayId, int? flatId, string? flatNumber)
    {
        var actor = _auth.GetCurrentUser();
        var refused = _guardAmountRule.Check(actor);
        if (refused != null) return StatementResult.Fail(refused);

        var stay = ResolveStay(stayId, flatId, flatNumber, actor!);
        if (stay == null)
        {
            return StatementResult.Fail(actor!.RoleId == RoleIds.Tenant
                ? CommandResult.Refused("You can view only your own stay.")
                : CommandResult.Invalid("A stay was not found for that flat."));
        }
        var access = _stayAccessRule.Check(actor, stay);
        if (access != null) return StatementResult.Fail(access);
        var staffRefused = RequireManagerAssignment(actor!);
        if (staffRefused != null) return StatementResult.Fail(staffRefused);
        return StatementResult.Success(ToAccount(stay, _buildings.GetBuilding()));
    }

    public ReceiptQueryResult GetReceipts()
    {
        var ledger = Get();
        if (ledger.ExitCode != ExitCode.Success) return ReceiptQueryResult.Fail(new CommandResult { ExitCode = ledger.ExitCode, Message = ledger.Message });
        var stayIds = ledger.Stays.Select(stay => stay.StayId).ToHashSet();
        var receipts = _ledger.GetReceipts()
            .Where(receipt => stayIds.Contains(receipt.StayId))
            .Select(receipt => ToReceiptView(receipt, "", StayBalance(receipt.StayId)))
            .ToList();
        return ReceiptQueryResult.Success(receipts);
    }

    public CommandResult RecordDeposit(DepositRequest request)
    {
        var actor = RequireMoneyWriter();
        if (actor.Error != null) return actor.Error;
        var today = BuildingToday();
        if (today.Error != null) return today.Error;
        var invalid = _validator.ValidateDeposit(request, today.Date);
        if (invalid != null) return invalid;
        var stay = _stays.GetCurrentByFlatId(request.FlatId);
        if (stay == null) return CommandResult.Refused("Record a deposit only after the tenant has moved in.");
        if (_ledger.HasDeposit(stay.Id)) return CommandResult.Refused("This stay already has a deposit line.");

        var line = _depositPosting.Create(stay.Id, request.Amount, null, "Deposit collected", null, actor.User!.Id, Timestamp());
        var id = _ledger.InsertLine(line, actor.User.Email);
        _audit.Insert(actor.User.Id, "DEPOSIT_COLLECTED", id, Timestamp(), actor.User.Email);
        var emailed = NotifyMoney(stay, "deposit", request.Amount, "Deposit collected after move-in.", id, actor.User.Email);
        return NoticeSaved.Result("Deposit recorded on this stay.", emailed);
    }

    public CommandResult RunRent(RentRunRequest request)
    {
        var actor = RequireMoneyWriter();
        if (actor.Error != null) return actor.Error;
        var invalid = _validator.ValidatePeriod(request.Period);
        if (invalid != null) return invalid;

        var created = 0;
        var emailed = true;
        foreach (var stay in _stays.GetCurrentStays())
        {
            if (!BuildingBillingCalendar.StayWasOccupiedInPeriod(stay.MoveIn, request.Period)) continue;
            if (_ledger.HasCharge(stay.Id, request.Period)) continue;
            var line = _rentRunPosting.Create(stay.Id, stay.MonthlyRent, request.Period, "Monthly rent", null, actor.User!.Id, Timestamp());
            var id = _ledger.InsertLine(line, actor.User.Email);
            emailed &= NotifyMoney(stay, "rent charge", stay.MonthlyRent, $"Rent posted for {request.Period}.", id, actor.User.Email);
            created++;
        }

        if (created == 0) return CommandResult.Success("No new rent charges were added for that period.");
        return NoticeSaved.Result($"Rent charges posted for {created} occupied flat(s).", emailed);
    }

    public PaymentReceiptView RecordPayment(PaymentRequest request)
    {
        var actor = RequireMoneyWriter();
        if (actor.Error != null) return PaymentReceiptView.Fail(actor.Error);
        var today = BuildingToday();
        if (today.Error != null) return PaymentReceiptView.Fail(today.Error);
        var invalid = _validator.ValidatePayment(request, today.Date);
        if (invalid != null) return PaymentReceiptView.Fail(invalid);

        if (!string.IsNullOrWhiteSpace(request.Key))
        {
            var existingByClientKey = _ledger.GetReceiptByKey(request.Key.Trim());
            if (existingByClientKey != null) return ExistingPayment(existingByClientKey, actor.User!);
        }

        var stay = _stays.GetCurrentByFlatId(request.FlatId);
        if (stay == null)
        {
            var closedStay = _stays.GetAllStays().LastOrDefault(item => item.FlatId == request.FlatId);
            if (closedStay != null)
            {
                var closedKey = PaymentKey(request, closedStay.Id);
                var existingClosed = _ledger.GetReceiptByKey(closedKey);
                if (existingClosed != null) return ExistingPayment(existingClosed, actor.User!);
            }

            return PaymentReceiptView.Fail(CommandResult.Refused("This flat has no current stay."));
        }

        var key = PaymentKey(request, stay.Id);
        var existing = _ledger.GetReceiptByKey(key);
        if (existing != null) return ExistingPayment(existing, actor.User!);

        var method = request.Method.Trim().ToUpperInvariant();
        var reason = string.IsNullOrWhiteSpace(request.Reason) ? method : request.Reason.Trim();
        var receipt = new PaymentReceipt
        {
            StayId = stay.Id,
            Amount = request.Amount,
            IdempotencyKey = key,
            Method = method,
            Reference = request.Reference.Trim(),
            PaidOn = request.Date,
            ReceiptNumber = $"R-{key}"
        };
        var line = _paymentPosting.Create(stay.Id, request.Amount, null, reason, null, actor.User!.Id, Timestamp());
        var receiptId = _ledger.InsertPayment(receipt, line, actor.User.Email);
        var balance = StayBalance(stay.Id);
        var emailed = NotifyPayment(stay, request.Amount, request.Reference.Trim(), balance, receiptId, actor.User.Email);
        _audit.Insert(actor.User.Id, "PAYMENT", receiptId, Timestamp(), actor.User.Email);
        var saved = _ledger.GetReceipt(receiptId)!;
        return ToReceiptView(saved, emailed
            ? "Payment recorded and receipt sent."
            : "Payment recorded. The receipt notice was not sent.", balance);
    }

    private PaymentReceiptView ExistingPayment(PaymentReceipt existing, User actor)
    {
        EnsurePaymentLine(existing, actor);
        return ToReceiptView(existing, "The original receipt was returned for this payment key.", StayBalance(existing.StayId));
    }

    private void EnsurePaymentLine(PaymentReceipt receipt, User actor)
    {
        var paymentLines = _ledger.GetLines(receipt.StayId).Count(line => line.Type == LedgerTypes.Payment);
        var receipts = _ledger.GetReceipts().Count(item => item.StayId == receipt.StayId);
        if (paymentLines >= receipts) return;

        var line = _paymentPosting.Create(receipt.StayId, receipt.Amount, null, receipt.Method, null, actor.Id, Timestamp());
        _ledger.InsertLine(line, actor.Email);
    }

    public CommandResult RecordAdjustment(AdjustmentRequest request)
    {
        var actor = RequireMoneyWriter();
        if (actor.Error != null) return actor.Error;
        var invalid = _validator.ValidateAdjustment(request);
        if (invalid != null) return invalid;
        var stay = _stays.GetCurrentByFlatId(request.FlatId);
        if (stay == null) return CommandResult.Refused("This flat has no current stay.");
        var line = _adjustmentPosting.Create(stay.Id, request.Amount, null, request.Reason.Trim(), null, actor.User!.Id, Timestamp());
        var id = _ledger.InsertLine(line, actor.User.Email);
        _audit.Insert(actor.User.Id, "ADJUSTMENT", id, Timestamp(), actor.User.Email);
        var emailed = NotifyMoney(stay, "adjustment", request.Amount, request.Reason.Trim(), id, actor.User.Email);
        return NoticeSaved.Result("Adjustment recorded as a new ledger line.", emailed);
    }

    public CommandResult RunFees(FeeRunRequest request)
    {
        var actor = _auth.GetCurrentUser();
        var refused = _guardAmountRule.Check(actor);
        if (refused != null) return refused;
        if (actor!.RoleId is not (RoleIds.Owner or RoleIds.Manager))
            return CommandResult.Refused("Only the owner or manager can run late fees.");
        if (request.FeeAmount != null)
            return CommandResult.Invalid("A fee amount cannot be sent with the late-fee command.");
        var staffRefused = RequireManagerAssignment(actor);
        if (staffRefused != null) return staffRefused;

        var building = _buildings.GetBuilding();
        if (building == null) return CommandResult.Refused("The building is not set up yet.");

        var posted = 0;
        var emailed = true;
        foreach (var stay in _stays.GetCurrentStays())
        {
            var lines = _ledger.GetLines(stay.Id);
            foreach (var charge in lines.Where(line => line.Type == LedgerTypes.Charge))
            {
                if (_ledger.HasLateFee(charge.Id)) continue;
                var open = _allocation.OpenAmount(charge, lines);
                if (open <= 0) continue;
                if (!_lateFeeRule.IsDue(building, charge, stay.MoveIn, _clock.UtcNow)) continue;
                var amount = _lateFeeRule.Amount(building, open);
                if (amount <= 0) continue;
                var fee = _lateFeePosting.Create(stay.Id, amount, charge.Period, "Late fee", charge.Id, actor.Id, Timestamp());
                var id = _ledger.InsertLine(fee, actor.Email);
                emailed &= NotifyMoney(stay, "late fee", amount, "The program posted the building late fee.", id, actor.Email);
                posted++;
            }
        }

        if (posted == 0) return CommandResult.Success("No late fee was due.");
        return NoticeSaved.Result($"Posted {posted} late fee line(s).", emailed);
    }

    public CommandResult ApplyDeposit(int stayId)
    {
        var actor = _auth.GetCurrentUser();
        if (actor == null) return CommandResult.Refused("Log in to apply a deposit.");
        if (actor.RoleId != RoleIds.Owner) return CommandResult.Refused("Only the owner can approve deposit application.");
        var stay = _stays.GetById(stayId);
        if (stay == null) return CommandResult.Invalid("Stay was not found.");
        if (stay.IsCurrent) return CommandResult.Refused("Apply the deposit after move-out is approved.");

        var lines = _ledger.GetLines(stay.Id);
        if (lines.Any(line => line.Type == LedgerTypes.DepositApplied))
            return CommandResult.Refused("The deposit for this stay is already applied.");
        var collected = lines.Where(line => line.Type == LedgerTypes.DepositCollected).Sum(line => line.Amount);
        if (collected <= 0) return CommandResult.Refused("This stay has no collected deposit.");

        var line = _depositAppliedPosting.Create(stay.Id, collected, null, "Deposit applied", null, actor.Id, Timestamp());
        var id = _ledger.InsertLine(line, actor.Email);
        _audit.Insert(actor.Id, "DEPOSIT_APPLIED", id, Timestamp(), actor.Email);
        var emailed = NotifyMoney(stay, "deposit applied", collected, "The collected deposit was applied after move-out.", id, actor.Email);
        return NoticeSaved.Result("Deposit applied. The collected deposit line stays on the statement.", emailed);
    }

    private StayAccountView ToAccount(Stay stay, Building? building)
    {
        var lines = _ledger.GetLines(stay.Id);
        IReadOnlyList<RentChargeView> rentCharges = building == null ? [] : GetRentCharges(lines, building, stay.MoveIn);
        return new StayAccountView
        {
            StayId = stay.Id,
            FlatId = stay.FlatId,
            FlatNumber = stay.FlatNumber,
            Floor = stay.Floor,
            TenantName = stay.TenantName,
            TenantEmail = stay.TenantEmail,
            IsCurrent = stay.IsCurrent,
            MoveIn = stay.MoveIn,
            MonthlyRent = stay.MonthlyRent,
            Balance = LedgerMath.Balance(lines),
            LateFee = LedgerMath.LateFeeTotal(lines),
            LastPaymentMethod = _ledger.GetLastReceipt(stay.Id)?.Method ?? LedgerMath.LastPaymentMethod(lines),
            LastPaymentDate = LedgerMath.LastPaymentDate(lines),
            DueDay = BuildingBillingCalendar.DueDayOfStay(stay.MoveIn),
            GraceDays = building?.GraceDays ?? 0,
            FeeType = building?.FeeType ?? "",
            FeeAmount = building?.FeeAmount ?? 0,
            RentCharges = rentCharges,
            Lines = lines.Select(ToLineView).ToList()
        };
    }

    private IReadOnlyList<RentChargeView> GetRentCharges(IReadOnlyList<LedgerLine> lines, Building building, string moveIn)
    {
        var today = BuildingBillingCalendar.LocalDate(building, _clock.UtcNow);
        var charges = new List<RentChargeView>();
        foreach (var charge in lines.Where(line => line.Type == LedgerTypes.Charge))
        {
            if (!BuildingBillingCalendar.TryGetDueDate(charge.Period, moveIn, out var dueDate)) continue;

            var amountRemaining = _allocation.OpenAmount(charge, lines);
            var graceEndsOn = dueDate.AddDays(building.GraceDays);
            var status = amountRemaining <= 0
                ? RentChargeStatuses.Paid
                : today < dueDate
                    ? RentChargeStatuses.Upcoming
                    : today == dueDate
                        ? RentChargeStatuses.Due
                        : today <= graceEndsOn
                            ? RentChargeStatuses.GracePeriod
                            : RentChargeStatuses.Overdue;

            charges.Add(new RentChargeView
            {
                ChargeLineId = charge.Id,
                Period = charge.Period!,
                ChargedAmount = charge.Amount,
                AmountRemaining = amountRemaining,
                DueDate = dueDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                GraceEndsOn = graceEndsOn.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                Status = status
            });
        }

        return charges.OrderBy(charge => charge.DueDate, StringComparer.Ordinal).ToList();
    }

    private Stay? ResolveStay(int? stayId, int? flatId, string? flatNumber, User actor)
    {
        if (stayId is > 0) return _stays.GetById(stayId.Value);
        if (flatId is > 0) return _stays.GetCurrentByFlatId(flatId.Value) ?? _stays.GetAllStays().LastOrDefault(stay => stay.FlatId == flatId.Value);
        if (!string.IsNullOrWhiteSpace(flatNumber))
            return _stays.GetCurrentByFlatNumber(flatNumber.Trim())
                ?? _stays.GetAllStays().LastOrDefault(stay => stay.FlatNumber == flatNumber.Trim() && (actor.RoleId != RoleIds.Tenant || stay.TenantUserId == actor.Id));
        if (actor.RoleId == RoleIds.Tenant)
            return _stays.GetCurrentByTenantId(actor.Id) ?? _stays.GetStaysForTenant(actor.Id).LastOrDefault();
        return null;
    }

    private IReadOnlyList<Stay> TenantStays(int tenantUserId) => _stays.GetStaysForTenant(tenantUserId);

    private (User? User, CommandResult? Error) RequireMoneyWriter()
    {
        var actor = _auth.GetCurrentUser();
        var refused = _guardAmountRule.Check(actor);
        if (refused != null) return (null, refused);
        if (actor!.RoleId != RoleIds.Manager)
            return (null, CommandResult.Refused("Only the assigned manager can record rent, payments, deposits, or adjustments."));
        var staffRefused = RequireManagerAssignment(actor);
        return staffRefused != null ? (null, staffRefused) : (actor, null);
    }

    private CommandResult? RequireManagerAssignment(User actor)
    {
        if (actor.RoleId != RoleIds.Manager) return null;
        var building = _buildings.GetBuilding();
        if (building == null) return CommandResult.Refused("The building is not set up yet.");
        return _staff.GetAssignments(building.Id).Any(item => item.UserId == actor.Id && item.RoleId == RoleIds.Manager)
            ? null
            : CommandResult.Refused("You are not assigned as a manager for this building.");
    }

    private bool NotifyPayment(Stay stay, decimal amount, string reference, decimal balance, int receiptId, string actorEmail)
    {
        var sent = true;
        var tenant = _users.GetById(stay.TenantUserId);
        if (tenant != null) sent &= _notices.SendPayment(tenant, stay.FlatNumber, amount, reference, balance, receiptId, actorEmail);
        foreach (var owner in _users.GetAll().Where(user => user.RoleId == RoleIds.Owner && user.Verified))
            sent &= _notices.SendPayment(owner, stay.FlatNumber, amount, reference, balance, receiptId, actorEmail);
        return sent;
    }

    private bool NotifyMoney(Stay stay, string action, decimal amount, string detail, int relatedId, string actorEmail)
    {
        var subject = MoneyNotice.Subject(stay.FlatNumber, action);
        var body = MoneyNotice.Body(stay.FlatNumber, stay.TenantName, action, amount, detail);
        var sent = _dispatch.SendUserId(stay.TenantUserId, subject, body, relatedId, actorEmail);
        sent &= _dispatch.SendOwners(subject, body, relatedId, actorEmail);
        sent &= _dispatch.SendAssigned(RoleIds.Manager, subject, body, relatedId, actorEmail);
        return sent;
    }

    private static LedgerLineView ToLineView(LedgerLine line) => new()
    {
        Id = line.Id,
        StayId = line.StayId,
        FlatNumber = line.FlatNumber,
        TenantName = line.TenantName,
        Type = line.Type,
        Amount = line.Amount,
        Period = line.Period,
        Reason = line.Reason,
        PostedAt = line.PostedAt
    };

    private static PaymentReceiptView ToReceiptView(PaymentReceipt receipt, string message, decimal? balance = null) => new()
    {
        Id = receipt.Id,
        ReceiptNumber = receipt.ReceiptNumber,
        FlatNumber = receipt.FlatNumber,
        Amount = receipt.Amount,
        Method = receipt.Method,
        Reference = receipt.Reference,
        PaidOn = receipt.PaidOn,
        RemainingBalance = balance ?? receipt.RemainingBalance,
        Message = message,
        ExitCode = ExitCode.Success
    };

    private static string PaymentKey(PaymentRequest request, int stayId)
    {
        if (!string.IsNullOrWhiteSpace(request.Key)) return request.Key.Trim();
        var raw = $"{stayId}|{request.Reference.Trim()}|{request.Amount.ToString(System.Globalization.CultureInfo.InvariantCulture)}|{request.Date.Trim()}";
        if (raw.Length <= LedgerLimits.MaximumKeyLength) return raw;
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(raw)));
    }

    private decimal StayBalance(int stayId) => LedgerMath.Balance(_ledger.GetLines(stayId));

    private (DateTime Date, CommandResult? Error) BuildingToday()
    {
        var building = _buildings.GetBuilding();
        return building == null
            ? (default, CommandResult.Refused("The building is not set up yet."))
            : (BuildingBillingCalendar.LocalDate(building, _clock.UtcNow), null);
    }

    private string Timestamp() => _clock.UtcNow.ToString("O");
}
