using RentLine.EmailTemplates;
using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Repositories;
using RentLine.Services.Interfaces;

namespace RentLine.Services;

public sealed class GateService : IGateService
{
    private readonly IGateRepository _gate;
    private readonly IStayRepository _stays;
    private readonly IRepairRepository _repairs;
    private readonly IBuildingRepository _buildings;
    private readonly IBuildingStaffRepository _staff;
    private readonly IAuthService _auth;
    private readonly CurrentTenantRule _tenantRule;
    private readonly GuestCheckInRule _guestRule;
    private readonly WorkerCheckInRule _workerRule;
    private readonly GateApprovalDateRule _approvalDateRule;
    private readonly GateCheckInOnceRule _checkInOnceRule;
    private readonly GateCheckOutRule _checkOutRule;
    private readonly NoticeDispatch _notices;
    private readonly IClock _clock;

    public GateService(
        IGateRepository gate,
        IStayRepository stays,
        IRepairRepository repairs,
        IBuildingRepository buildings,
        IBuildingStaffRepository staff,
        IAuthService auth,
        CurrentTenantRule tenantRule,
        GuestCheckInRule guestRule,
        WorkerCheckInRule workerRule,
        GateApprovalDateRule approvalDateRule,
        GateCheckInOnceRule checkInOnceRule,
        GateCheckOutRule checkOutRule,
        NoticeDispatch notices,
        IClock clock)
    {
        _gate = gate;
        _stays = stays;
        _repairs = repairs;
        _buildings = buildings;
        _staff = staff;
        _auth = auth;
        _tenantRule = tenantRule;
        _guestRule = guestRule;
        _workerRule = workerRule;
        _approvalDateRule = approvalDateRule;
        _checkInOnceRule = checkInOnceRule;
        _checkOutRule = checkOutRule;
        _notices = notices;
        _clock = clock;
    }

    public GuestQueryResult GetGuests()
    {
        var actor = _auth.GetCurrentUser();
        if (actor == null) return GuestQueryResult.Fail(CommandResult.Refused("Log in to view guest approvals."));
        if (actor.RoleId == RoleIds.Tenant)
            return GuestQueryResult.Success(_gate.GetGuests(actor.Id).Select(ToGuestView).ToList());
        if (actor.RoleId is RoleIds.Manager or RoleIds.Guard)
        {
            var assigned = RequireAssignedStaff(actor);
            if (assigned != null) return GuestQueryResult.Fail(assigned);
        }

        if (actor.RoleId is RoleIds.Owner or RoleIds.Manager or RoleIds.Guard)
            return GuestQueryResult.Success(_gate.GetGuests(null).Select(ToGuestView).ToList());
        return GuestQueryResult.Fail(CommandResult.Refused("This role cannot view guest approvals."));
    }

    public ApprovedVisitorQueryResult GetApproved()
    {
        var actor = _auth.GetCurrentUser();
        if (actor == null) return ApprovedVisitorQueryResult.Fail(CommandResult.Refused("Log in to view approved visitors."));
        if (actor.RoleId is not (RoleIds.Owner or RoleIds.Manager or RoleIds.Guard))
            return ApprovedVisitorQueryResult.Fail(CommandResult.Refused("This role cannot view approved visitors."));
        if (actor.RoleId is RoleIds.Manager or RoleIds.Guard)
        {
            var assigned = RequireAssignedStaff(actor);
            if (assigned != null) return ApprovedVisitorQueryResult.Fail(assigned);
        }

        var today = Today();
        var entries = _gate.GetEntries();
        var guests = _gate.GetGuests(null).Select(guest => ToApprovedView(
            guest.Id,
            GateKinds.Guest,
            guest.GuestName,
            guest.Phone,
            guest.FlatNumber,
            guest.Date,
            today,
            entries));
        var workers = _repairs.GetAll()
            .Where(IsOpenAssignment)
            .Select(repair => ToApprovedView(
                repair.Id,
                GateKinds.Worker,
                repair.WorkerName ?? "",
                repair.WorkerPhone ?? "",
                repair.FlatNumber,
                (repair.ScheduledAt ?? "")[..Math.Min(10, (repair.ScheduledAt ?? "").Length)],
                today,
                entries));
        return ApprovedVisitorQueryResult.Success(guests.Concat(workers).ToList());
    }

    public CommandResult ApproveGuest(GuestApprovalRequest request)
    {
        var actor = _auth.GetCurrentUser();
        var refused = _tenantRule.Check(actor);
        if (refused != null) return refused;
        var stay = _stays.GetCurrentByTenantId(actor!.Id);
        if (stay == null) return CommandResult.Refused("Approve a guest only for the flat you occupy.");
        var invalid = ValidateGuest(request);
        if (invalid != null) return invalid;

        var id = _gate.InsertGuest(new GuestApproval
        {
            FlatId = stay.FlatId,
            StayId = stay.Id,
            TenantUserId = actor.Id,
            GuestName = request.GuestName.Trim(),
            Phone = (request.Phone ?? "").Trim(),
            Date = request.Date.Trim(),
            FlatNumber = stay.FlatNumber
        }, Timestamp(), actor.Email);
        var emailed = NotifyGate(stay.FlatNumber, request.GuestName.Trim(), stay.TenantUserId, "guest approved", $"Approved for {request.Date.Trim()}.", id, actor.Email);
        return NoticeSaved.Result("Guest approved for that date.", emailed);
    }

    public CommandResult UpdateGuest(int id, GuestApprovalRequest request)
    {
        var actor = _auth.GetCurrentUser();
        var refused = _tenantRule.Check(actor);
        if (refused != null) return refused;
        var guest = _gate.GetGuest(id);
        if (guest == null || guest.TenantUserId != actor!.Id)
            return CommandResult.Refused("You can change a guest approval only for your own flat.");
        var invalid = ValidateGuest(request);
        if (invalid != null) return invalid;
        if (!_gate.UpdateGuest(id, request.GuestName.Trim(), (request.Phone ?? "").Trim(), request.Date.Trim(), Timestamp(), actor.Email))
            return CommandResult.Invalid("Guest approval was not found.");
        var emailed = NotifyGate(guest.FlatNumber, request.GuestName.Trim(), actor.Id, "guest updated", $"Approved for {request.Date.Trim()}.", id, actor.Email);
        return NoticeSaved.Result("Guest approval updated.", emailed);
    }

    public CommandResult DeleteGuest(int id)
    {
        var actor = _auth.GetCurrentUser();
        if (actor == null) return CommandResult.Refused("Log in to delete a guest approval.");
        var guest = _gate.GetGuest(id);
        if (guest == null) return CommandResult.Invalid("Guest approval was not found.");
        if (actor.RoleId != RoleIds.Owner && guest.TenantUserId != actor.Id)
            return CommandResult.Refused("You can delete a guest approval only for your own flat.");
        if (!_gate.DeleteGuest(id)) return CommandResult.Invalid("Guest approval was not found.");
        var emailed = NotifyGate(guest.FlatNumber, guest.GuestName, guest.TenantUserId, "guest deleted", "The guest approval was removed.", id, actor.Email);
        return NoticeSaved.Result("Guest approval deleted.", emailed);
    }

    public GateQueryResult GetEntries()
    {
        var actor = _auth.GetCurrentUser();
        if (actor == null) return GateQueryResult.Fail(CommandResult.Refused("Log in to view gate entries."));
        if (actor.RoleId == RoleIds.Guard)
        {
            var assigned = RequireAssignedStaff(actor);
            if (assigned != null) return GateQueryResult.Fail(assigned);
            return GateQueryResult.Success(_gate.GetEntries().Select(ToEntryView).ToList());
        }

        if (actor.RoleId == RoleIds.Tenant)
        {
            var stay = _stays.GetCurrentByTenantId(actor.Id) ?? _stays.GetStaysForTenant(actor.Id).LastOrDefault();
            var recent = stay == null ? [] : _gate.GetEntriesForFlat(stay.FlatId).Select(ToEntryView).ToList();
            return GateQueryResult.Success(recent, recent);
        }

        if (actor.RoleId == RoleIds.Manager)
        {
            var assigned = RequireAssignedStaff(actor);
            if (assigned != null) return GateQueryResult.Fail(assigned);
            return GateQueryResult.Success(_gate.GetEntries().Select(ToEntryView).ToList());
        }

        if (actor.RoleId == RoleIds.Owner)
            return GateQueryResult.Success(_gate.GetEntries().Select(ToEntryView).ToList());
        return GateQueryResult.Fail(CommandResult.Refused("This role cannot view gate entries."));
    }

    public CommandResult CheckIn(GateCheckInRequest request)
    {
        var actor = _auth.GetCurrentUser();
        if (actor == null) return CommandResult.Refused("Log in to check in a visitor.");
        if (actor.RoleId != RoleIds.Guard) return CommandResult.Refused("Only the assigned guard can check in a guest or worker.");
        var assigned = RequireAssignedGuard(actor);
        if (assigned != null) return assigned;

        var stay = ResolveStay(request);
        if (stay == null) return CommandResult.Invalid("Choose an occupied flat.");
        var kind = request.Kind.Trim().ToUpperInvariant();
        if (!GateKinds.IsKnown(kind)) return CommandResult.Invalid("Kind must be GUEST or WORKER.");
        if (string.IsNullOrWhiteSpace(request.Name)) return CommandResult.Invalid("Enter the visitor name.");

        var direction = string.IsNullOrWhiteSpace(request.Direction) ? GateKinds.In : request.Direction.Trim().ToUpperInvariant();
        if (direction is not (GateKinds.In or GateKinds.Out))
            return CommandResult.Invalid("Direction must be IN or OUT.");

        var today = Today();
        var visit = GateVisit.For(_gate.GetEntries(), stay.FlatNumber, request.Name.Trim(), kind, today);
        var visitRefused = direction == GateKinds.In
            ? RefuseCheckIn(stay, request.Name.Trim(), kind, today, visit)
            : RefuseCheckOut(stay, request.Name.Trim(), kind, today, visit);
        if (visitRefused != null) return visitRefused;

        var building = _buildings.GetBuilding()!;

        var id = _gate.InsertEntry(new GateEntry
        {
            BuildingId = building.Id,
            FlatId = stay.FlatId,
            PersonName = request.Name.Trim(),
            Kind = kind,
            Direction = direction,
            EnteredAt = Timestamp(),
            GuardUserId = actor.Id,
            FlatNumber = stay.FlatNumber
        }, actor.Email);
        var emailed = NotifyGate(stay.FlatNumber, request.Name.Trim(), stay.TenantUserId, "check-in", $"{kind} {direction}.", id, actor.Email);
        return NoticeSaved.Result("Gate entry recorded.", emailed);
    }

    public CommandResult UpdateEntry(int id, GateCheckInRequest request)
    {
        var actor = _auth.GetCurrentUser();
        if (actor == null || actor.RoleId != RoleIds.Guard)
            return CommandResult.Refused("Only the assigned guard can update a gate entry.");
        var assigned = RequireAssignedGuard(actor);
        if (assigned != null) return assigned;
        var kind = request.Kind.Trim().ToUpperInvariant();
        var direction = request.Direction.Trim().ToUpperInvariant();
        if (!GateKinds.IsKnown(kind) || direction is not (GateKinds.In or GateKinds.Out))
            return CommandResult.Invalid("Enter a valid kind and direction.");
        var entry = _gate.GetEntry(id);
        if (entry == null) return CommandResult.Invalid("Gate entry was not found.");
        if (!_gate.UpdateEntry(id, request.Name.Trim(), kind, direction, Timestamp(), actor.Email))
            return CommandResult.Invalid("Gate entry was not found.");
        var stay = _stays.GetCurrentByFlatId(entry.FlatId);
        var emailed = stay == null || NotifyGate(entry.FlatNumber, request.Name.Trim(), stay.TenantUserId, "entry updated", $"{kind} {direction}.", id, actor.Email);
        return NoticeSaved.Result("Gate entry updated.", emailed);
    }

    public CommandResult DeleteEntry(int id)
    {
        var actor = _auth.GetCurrentUser();
        if (actor == null) return CommandResult.Refused("Log in to delete a gate entry.");
        if (actor.RoleId is not (RoleIds.Owner or RoleIds.Guard))
            return CommandResult.Refused("Only the owner or assigned guard can delete a gate entry.");
        var entry = _gate.GetEntry(id);
        if (entry == null) return CommandResult.Invalid("Gate entry was not found.");
        if (!_gate.DeleteEntry(id)) return CommandResult.Invalid("Gate entry was not found.");
        var stay = _stays.GetCurrentByFlatId(entry.FlatId) ?? _stays.GetAllStays().LastOrDefault(item => item.FlatId == entry.FlatId);
        var emailed = stay == null || NotifyGate(entry.FlatNumber, entry.PersonName, stay.TenantUserId, "entry deleted", "The gate entry was removed.", id, actor.Email);
        return NoticeSaved.Result("Gate entry deleted.", emailed);
    }

    private bool NotifyGate(string flatNumber, string personName, int tenantUserId, string action, string detail, int relatedId, string actorEmail)
    {
        var subject = GateNotice.Subject(flatNumber, action);
        var body = GateNotice.Body(flatNumber, personName, action, detail);
        var sent = _notices.SendOwners(subject, body, relatedId, actorEmail);
        sent &= _notices.SendAssigned(RoleIds.Manager, subject, body, relatedId, actorEmail);
        sent &= _notices.SendAssigned(RoleIds.Guard, subject, body, relatedId, actorEmail);
        sent &= _notices.SendUserId(tenantUserId, subject, body, relatedId, actorEmail);
        return sent;
    }

    private Stay? ResolveStay(GateCheckInRequest request)
    {
        if (request.FlatId > 0) return _stays.GetCurrentByFlatId(request.FlatId);
        if (!string.IsNullOrWhiteSpace(request.FlatNumber)) return _stays.GetCurrentByFlatNumber(request.FlatNumber.Trim());
        return null;
    }

    private CommandResult? RequireAssignedGuard(User actor) => RequireAssignedStaff(actor);

    private CommandResult? RequireAssignedStaff(User actor)
    {
        var building = _buildings.GetBuilding();
        if (building == null) return CommandResult.Refused("The building is not set up yet.");
        if (_staff.GetAssignments(building.Id).Any(item => item.UserId == actor.Id && item.RoleId == actor.RoleId))
            return null;
        return actor.RoleId == RoleIds.Guard
            ? CommandResult.Refused("You are not assigned as a guard for this building.")
            : CommandResult.Refused("You are not assigned as a manager for this building.");
    }

    private CommandResult? RefuseCheckIn(Stay stay, string name, string kind, string today, GateVisit visit)
    {
        var approvalRefused = RefuseMissingApproval(stay, name, kind, today);
        if (approvalRefused != null) return approvalRefused;
        return _checkInOnceRule.Check(visit.CheckedIn);
    }

    private CommandResult? RefuseCheckOut(Stay stay, string name, string kind, string today, GateVisit visit)
    {
        if (!visit.CheckedIn && HasOutdatedApproval(stay, name, kind, today))
            return _approvalDateRule.Outdated();
        return _checkOutRule.Check(visit.CheckedIn, visit.Inside);
    }

    private CommandResult? RefuseMissingApproval(Stay stay, string name, string kind, string today)
    {
        if (kind == GateKinds.Guest)
        {
            var approval = _gate.FindApproval(stay.FlatId, name, today);
            if (approval != null) return _approvalDateRule.Check(approval.Date, today);
            return HasOutdatedGuest(stay.FlatId, name, today)
                ? _approvalDateRule.Outdated()
                : _guestRule.Check(null);
        }

        if (_repairs.HasAssignmentOnDate(stay.FlatId, today)) return null;
        return HasOutdatedWorker(stay.FlatId, name, today)
            ? _approvalDateRule.Outdated()
            : _workerRule.Check(false);
    }

    private bool HasOutdatedApproval(Stay stay, string name, string kind, string today) =>
        kind == GateKinds.Guest
            ? HasOutdatedGuest(stay.FlatId, name, today)
            : HasOutdatedWorker(stay.FlatId, name, today);

    private bool HasOutdatedGuest(int flatId, string name, string today) =>
        _gate.GetGuests(null).Any(guest =>
            guest.FlatId == flatId
            && string.Equals(guest.GuestName, name, StringComparison.OrdinalIgnoreCase)
            && string.CompareOrdinal(guest.Date, today) < 0);

    private bool HasOutdatedWorker(int flatId, string name, string today) =>
        _repairs.GetAll().Any(repair =>
            repair.FlatId == flatId
            && string.Equals(repair.WorkerName, name, StringComparison.OrdinalIgnoreCase)
            && string.CompareOrdinal((repair.ScheduledAt ?? "")[..Math.Min(10, (repair.ScheduledAt ?? "").Length)], today) < 0);

    private ApprovedVisitorView ToApprovedView(
        int id,
        string kind,
        string name,
        string phone,
        string flatNumber,
        string date,
        string today,
        IReadOnlyList<GateEntry> entries)
    {
        var visit = GateVisit.For(entries, flatNumber, name, kind, date);
        var openToday = date == today;
        return new ApprovedVisitorView
        {
            Id = id,
            Kind = kind,
            Name = name,
            Phone = phone,
            FlatNumber = flatNumber,
            Date = date,
            Inside = visit.Inside,
            Status = GateVisit.Status(date, today, visit),
            CanCheckIn = openToday && !visit.CheckedIn,
            CanCheckOut = openToday && visit.Inside
        };
    }

    private static bool IsOpenAssignment(Repair repair) =>
        !string.IsNullOrWhiteSpace(repair.WorkerName)
        && repair.Status is RepairStatuses.Assigned or RepairStatuses.Scheduled or RepairStatuses.InProgress;

    private string Today()
    {
        var building = _buildings.GetBuilding();
        return building == null
            ? DateOnly.FromDateTime(_clock.UtcNow).ToString(OccupancyLimits.DateFormat)
            : BuildingBillingCalendar.LocalDateText(building, _clock.UtcNow);
    }

    private static GuestApprovalView ToGuestView(GuestApproval guest) => new()
    {
        Id = guest.Id,
        FlatNumber = guest.FlatNumber,
        GuestName = guest.GuestName,
        Phone = guest.Phone,
        Date = guest.Date
    };

    private CommandResult? ValidateGuest(GuestApprovalRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.GuestName) || request.GuestName.Trim().Length > ComplaintLimits.MaximumGuestNameLength)
            return CommandResult.Invalid("Enter the guest name.");
        if (!PhoneNumber.HasTenDigits((request.Phone ?? "").Trim()))
            return CommandResult.Invalid("Phone number must be 10 digits.");
        if (!OccupancyValidator.TryDate(request.Date, out _))
            return CommandResult.Invalid("Enter a valid guest date.");
        if (string.CompareOrdinal(request.Date.Trim(), Today()) < 0)
            return CommandResult.Invalid("Choose today or a later guest date.");
        return null;
    }

    private static GateEntryView ToEntryView(GateEntry entry) => new()
    {
        Id = entry.Id,
        FlatNumber = entry.FlatNumber,
        PersonName = entry.PersonName,
        Kind = entry.Kind,
        Direction = entry.Direction,
        EnteredAt = entry.EnteredAt,
        GuardName = entry.GuardName
    };

    private string Timestamp() => _clock.UtcNow.ToString("O");
}
