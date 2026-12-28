using System.Text.Json;
using RentLine.EmailTemplates;
using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Repositories;
using RentLine.Services.Interfaces;

namespace RentLine.Services;

public sealed class OccupancyService : IOccupancyService
{
    private readonly IOccupancyRepository _occupancy;
    private readonly IBuildingRepository _buildings;
    private readonly IBuildingStaffRepository _staff;
    private readonly IUserRepository _users;
    private readonly IAuthService _auth;
    private readonly BuildingOwnerRule _ownerRule;
    private readonly OccupancyViewRule _viewRule;
    private readonly OccupancyApplyRule _applyRule;
    private readonly OccupancyValidator _validator;
    private readonly IStayRepository _stays;
    private readonly ILedgerRepository _ledger;
    private readonly IComplaintRepository _complaints;
    private readonly DamagePosting _damagePosting;
    private readonly IAuditLogRepository _audit;
    private readonly NoticeDispatch _notices;
    private readonly IClock _clock;

    public OccupancyService(
        IOccupancyRepository occupancy,
        IBuildingRepository buildings,
        IBuildingStaffRepository staff,
        IUserRepository users,
        IAuthService auth,
        BuildingOwnerRule ownerRule,
        OccupancyViewRule viewRule,
        OccupancyApplyRule applyRule,
        OccupancyValidator validator,
        IStayRepository stays,
        ILedgerRepository ledger,
        IComplaintRepository complaints,
        DamagePosting damagePosting,
        IAuditLogRepository audit,
        NoticeDispatch notices,
        IClock clock)
    {
        _occupancy = occupancy;
        _buildings = buildings;
        _staff = staff;
        _users = users;
        _auth = auth;
        _ownerRule = ownerRule;
        _viewRule = viewRule;
        _applyRule = applyRule;
        _validator = validator;
        _stays = stays;
        _ledger = ledger;
        _complaints = complaints;
        _damagePosting = damagePosting;
        _audit = audit;
        _notices = notices;
        _clock = clock;
    }

    public OccupancyResult Get()
    {
        var actor = _auth.GetCurrentUser();
        var refused = _viewRule.Check(actor);
        if (refused != null) return OccupancyResult.Fail(refused);

        var building = _buildings.GetBuilding();
        if (building == null) return OccupancyResult.Success([], [], []);

        var assignmentRefused = RequireAssignedStaff(actor!, building.Id);
        if (assignmentRefused != null) return OccupancyResult.Fail(assignmentRefused);

        return OccupancyResult.Success(
            AvailableFlatsFor(actor!, building.Id),
            ApplicationsFor(actor!),
            CurrentOccupancyFor(actor!),
            MoveOutRequestsFor(actor!),
            VacantFlatsFor(actor!, building.Id));
    }

    public CommandResult SubmitApplication(OccupancyApplicationRequest request)
    {
        var actor = _auth.GetCurrentUser();
        var refused = _applyRule.Check(actor);
        if (refused != null) return refused;

        var building = _buildings.GetBuilding();
        if (building == null) return CommandResult.Refused("The building is not set up yet.");
        if (actor!.RoleId == RoleIds.Manager && !IsAssigned(building.Id, actor.Id, RoleIds.Manager))
            return CommandResult.Refused("You are not assigned as a manager for this building.");

        var invalid = _validator.ValidateApplication(request, BuildingBillingCalendar.LocalDate(building, _clock.UtcNow));
        if (invalid != null) return invalid;

        var tenant = ResolveApplicant(actor, request.TenantEmail);
        if (tenant.Error != null) return tenant.Error;

        var occupancyRefused = RefuseIfStayOrPending(tenant.User!, request.FlatId, building.Id);
        if (occupancyRefused != null) return occupancyRefused;

        var requestId = _occupancy.InsertApplication(
            request.FlatId,
            tenant.User!.Id,
            actor.Id,
            request,
            JsonSerializer.Serialize(request.Occupants),
            Timestamp(),
            actor.Email);
        var application = _occupancy.GetApplication(requestId)!;
        var emailed = NotifyOccupancy(application, "application received", "The owner will review identity and decide.");
        return NoticeSaved.Result("Flat application sent to the owner for identity review and approval.", emailed);
    }

    public OccupancyApplicationQueryResult GetApplication(int requestId)
    {
        var actor = _auth.GetCurrentUser();
        var refused = _viewRule.Check(actor);
        if (refused != null) return OccupancyApplicationQueryResult.Fail(refused);
        if (actor!.RoleId == RoleIds.Guard)
            return OccupancyApplicationQueryResult.Fail(CommandResult.Refused("A guard cannot open a flat application."));
        if (requestId <= 0) return OccupancyApplicationQueryResult.Fail(CommandResult.Invalid("Enter a valid application id."));

        var application = _occupancy.GetApplication(requestId);
        if (application == null) return OccupancyApplicationQueryResult.Fail(CommandResult.Invalid("Flat application was not found."));
        if (actor.RoleId == RoleIds.Tenant && application.TenantUserId != actor.Id)
            return OccupancyApplicationQueryResult.Fail(CommandResult.Refused("You can view only your own application."));
        if (actor.RoleId == RoleIds.Manager && application.RequestedByUserId != actor.Id)
            return OccupancyApplicationQueryResult.Fail(CommandResult.Refused("You can view only applications you submitted."));
        return OccupancyApplicationQueryResult.Success(ToView(application));
    }

    public CommandResult WithdrawApplication(int requestId)
    {
        var actor = _auth.GetCurrentUser();
        if (actor == null) return CommandResult.Refused("Log in to withdraw a flat application.");
        if (actor.RoleId is not (RoleIds.Owner or RoleIds.Tenant or RoleIds.Manager))
            return CommandResult.Refused("This role cannot withdraw a flat application.");
        if (requestId <= 0) return CommandResult.Invalid("Enter a valid application id.");

        var application = _occupancy.GetApplication(requestId);
        if (application == null || application.Status != OccupancyStatuses.Pending)
            return CommandResult.Refused("Only a pending flat application can be withdrawn.");
        if (actor.RoleId == RoleIds.Tenant && application.TenantUserId != actor.Id)
            return CommandResult.Refused("You can withdraw only your own application.");
        if (actor.RoleId == RoleIds.Manager && application.RequestedByUserId != actor.Id)
            return CommandResult.Refused("You can withdraw only applications you submitted.");
        if (!_occupancy.WithdrawApplication(requestId, Timestamp(), actor.Email))
            return CommandResult.Refused("Only a pending flat application can be withdrawn.");

        var emailed = NotifyOccupancy(application, "application withdrawn", "The pending application was withdrawn.");
        return NoticeSaved.Result("Flat application withdrawn.", emailed);
    }

    public CommandResult MarkIdentityChecked(int requestId, IdentityCheckRequest request)
    {
        var actor = _auth.GetCurrentUser();
        var refused = _ownerRule.Check(actor);
        if (refused != null) return refused;
        if (requestId <= 0) return CommandResult.Invalid("Enter a valid application id.");

        var invalid = _validator.ValidateIdentityNote(request.Note);
        if (invalid != null) return invalid;

        var application = _occupancy.GetApplication(requestId);
        if (application == null || application.Status != OccupancyStatuses.Pending)
            return CommandResult.Invalid("A pending flat application was not found.");
        if (!_occupancy.MarkIdentityChecked(requestId, request.Verified, request.Note, Timestamp(), actor!.Email))
            return CommandResult.Refused("The application changed before the identity check could be saved.");

        var emailed = NotifyOccupancy(application, "identity check recorded", request.Verified
            ? "Identity was verified in person."
            : "Identity check was unsuccessful.");
        return NoticeSaved.Result(request.Verified
            ? "Identity check recorded. The owner can now decide this application."
            : "Identity check recorded as unsuccessful. The owner can decline this application.", emailed);
    }

    public CommandResult ApproveApplication(int requestId, OccupancyDecisionRequest request)
    {
        var actor = _auth.GetCurrentUser();
        var refused = _ownerRule.Check(actor);
        if (refused != null) return refused;
        if (requestId <= 0) return CommandResult.Invalid("Enter a valid application id.");

        var building = _buildings.GetBuilding();
        if (building == null) return CommandResult.Refused("The building is not set up yet.");
        var today = BuildingBillingCalendar.LocalDate(building, _clock.UtcNow);
        var invalidDate = _validator.ValidateMoveInDate(request.MoveInDate, today);
        if (invalidDate != null) return invalidDate;

        _validator.TryMoveInDate(request.MoveInDate, today, out var parsedMoveInDate);
        var application = _occupancy.GetApplication(requestId);
        var result = _occupancy.ApproveApplication(requestId, _validator.FormatDate(parsedMoveInDate), Timestamp(), actor!.Email);
        if (result != OccupancyWriteResult.Success) return ApproveResult(result);
        var emailed = application == null || NotifyOccupancy(application, "approved", "The tenant is assigned. Record the deposit next.");
        return NoticeSaved.Result("Application approved and tenant assigned to the flat. Record the deposit next.", emailed);
    }

    public CommandResult DeclineApplication(int requestId, OccupancyDecisionRequest request)
    {
        var actor = _auth.GetCurrentUser();
        var refused = _ownerRule.Check(actor);
        if (refused != null) return refused;
        if (requestId <= 0) return CommandResult.Invalid("Enter a valid application id.");

        var invalid = _validator.ValidateDeclineReason(request.Reason);
        if (invalid != null) return invalid;
        var application = _occupancy.GetApplication(requestId);
        if (!_occupancy.DeclineApplication(requestId, request.Reason, Timestamp(), actor!.Email))
            return CommandResult.Refused("Only a pending flat application can be declined.");
        var emailed = application == null || NotifyOccupancy(application, "declined", request.Reason);
        return NoticeSaved.Result("Flat application declined.", emailed);
    }

    public CommandResult DirectAssign(DirectTenantAssignmentRequest request)
    {
        var actor = _auth.GetCurrentUser();
        var refused = _ownerRule.Check(actor);
        if (refused != null) return refused;

        var building = _buildings.GetBuilding();
        if (building == null) return CommandResult.Refused("The building is not set up yet.");

        var invalid = _validator.ValidateDirectAssignment(request, BuildingBillingCalendar.LocalDate(building, _clock.UtcNow));
        if (invalid != null) return invalid;

        var flat = _buildings.GetFlat(request.FlatId);
        if (flat == null || flat.BuildingId != building.Id)
            return CommandResult.Invalid("Choose a flat in this building.");

        var tenant = VerifiedTenant(request.TenantEmail);
        if (tenant == null)
            return CommandResult.Invalid("A verified tenant account is required for assignment.");

        _validator.TryMoveInDate(request.MoveInDate, BuildingBillingCalendar.LocalDate(building, _clock.UtcNow), out var parsedMoveInDate);
        var result = _occupancy.DirectAssign(
            flat.Id,
            tenant.Id,
            actor!.Id,
            _validator.FormatDate(parsedMoveInDate),
            request.Reason,
            Timestamp(),
            actor.Email);
        if (result != OccupancyWriteResult.Success) return DirectAssignResult(result);
        var emailed = NotifyDirectAssign(flat.Number, tenant, request.Reason);
        return NoticeSaved.Result("Tenant assigned directly. The identity-check exception and reason were recorded. Record the deposit next.", emailed);
    }

    public CommandResult RequestMoveOut(MoveOutRequestDto request)
    {
        var actor = _auth.GetCurrentUser();
        if (actor == null) return CommandResult.Refused("Log in to request a move-out.");
        if (actor.RoleId != RoleIds.Manager)
            return CommandResult.Refused("Only the assigned manager can request a move-out.");

        var building = _buildings.GetBuilding();
        if (building == null) return CommandResult.Refused("The building is not set up yet.");
        if (!IsAssigned(building.Id, actor.Id, RoleIds.Manager))
            return CommandResult.Refused("You are not assigned as a manager for this building.");
        if (request.FlatId <= 0) return CommandResult.Invalid("Choose a flat.");

        var stay = _stays.GetCurrentByFlatId(request.FlatId);
        if (stay == null) return CommandResult.Refused("This flat has no current tenant to move out.");
        var invalidDate = _validator.ValidateMoveOutDate(request.MoveOutDate, stay.MoveIn);
        if (invalidDate != null) return invalidDate;
        if (_occupancy.HasPendingMoveOut(stay.FlatId))
            return CommandResult.Refused("A move-out request is already pending for this flat.");

        OccupancyValidator.TryDate(request.MoveOutDate, out var parsed);
        var id = _occupancy.InsertMoveOut(stay.FlatId, stay.TenantUserId, actor.Id, _validator.FormatDate(parsed), Timestamp(), actor.Email);
        _audit.Insert(actor.Id, "MOVE_OUT_REQUEST", id, Timestamp(), actor.Email);
        var emailed = NotifyMoveOut(stay.FlatNumber, stay.TenantName, stay.TenantUserId, "requested", "The owner will approve or decline this request.", id, actor.Email);
        return NoticeSaved.Result("Move-out request sent to the owner for approval.", emailed);
    }

    public MoveOutQueryResult GetMoveOuts()
    {
        var occupancy = Get();
        if (occupancy.ExitCode != ExitCode.Success) return MoveOutQueryResult.Fail(CommandResult.Refused(occupancy.Message));
        return MoveOutQueryResult.Many(occupancy.MoveOutRequests);
    }

    public MoveOutQueryResult GetMoveOut(int requestId)
    {
        var actor = _auth.GetCurrentUser();
        var refused = _viewRule.Check(actor);
        if (refused != null) return MoveOutQueryResult.Fail(refused);
        if (actor!.RoleId is RoleIds.Guard or RoleIds.Tenant)
            return MoveOutQueryResult.Fail(CommandResult.Refused("This role cannot open a move-out request."));
        if (requestId <= 0) return MoveOutQueryResult.Fail(CommandResult.Invalid("Enter a valid move-out request id."));

        var request = _occupancy.GetMoveOutRequest(requestId);
        if (request == null) return MoveOutQueryResult.Fail(CommandResult.Invalid("Move-out request was not found."));
        if (actor.RoleId == RoleIds.Manager && request.RequestedByEmail != actor.Email)
            return MoveOutQueryResult.Fail(CommandResult.Refused("You can view only move-out requests you submitted."));
        return MoveOutQueryResult.One(ToMoveOutView(request));
    }

    public CommandResult UpdateMoveOut(int requestId, MoveOutRequestDto request)
    {
        var actor = _auth.GetCurrentUser();
        if (actor == null) return CommandResult.Refused("Log in to update a move-out request.");
        if (actor.RoleId != RoleIds.Manager)
            return CommandResult.Refused("Only the assigned manager can update a pending move-out request.");
        var pending = _occupancy.GetMoveOutRequest(requestId);
        if (pending == null) return CommandResult.Invalid("Move-out request was not found.");
        if (pending.Status != OccupancyStatuses.Pending)
            return CommandResult.Refused("Only a pending move-out request can be updated.");
        if (pending.RequestedByEmail != actor.Email)
            return CommandResult.Refused("You can update only move-out requests you submitted.");

        var stay = _stays.GetCurrentByFlatId(pending.FlatId);
        if (stay == null) return CommandResult.Refused("This flat has no current stay to move out.");
        var invalidDate = _validator.ValidateMoveOutDate(request.MoveOutDate, stay.MoveIn);
        if (invalidDate != null) return invalidDate;
        OccupancyValidator.TryDate(request.MoveOutDate, out var parsed);
        if (!_occupancy.UpdateMoveOutDate(requestId, _validator.FormatDate(parsed), Timestamp(), actor.Email))
            return CommandResult.Refused("Only a pending move-out request can be updated.");

        var emailed = NotifyMoveOut(pending.FlatNumber, pending.TenantName, pending.TenantUserId, "updated", "The requested move-out date was changed.", requestId, actor.Email);
        return NoticeSaved.Result("Move-out request updated.", emailed);
    }

    public CommandResult WithdrawMoveOut(int requestId)
    {
        var actor = _auth.GetCurrentUser();
        if (actor == null) return CommandResult.Refused("Log in to withdraw a move-out request.");
        if (actor.RoleId is not (RoleIds.Owner or RoleIds.Manager))
            return CommandResult.Refused("Only the owner or assigned manager can withdraw a move-out request.");
        var pending = _occupancy.GetMoveOutRequest(requestId);
        if (pending == null) return CommandResult.Invalid("Move-out request was not found.");
        if (pending.Status != OccupancyStatuses.Pending)
            return CommandResult.Refused("Only a pending move-out request can be withdrawn.");
        if (actor.RoleId == RoleIds.Manager && pending.RequestedByEmail != actor.Email)
            return CommandResult.Refused("You can withdraw only move-out requests you submitted.");
        if (!_occupancy.WithdrawMoveOut(requestId, Timestamp(), actor.Email))
            return CommandResult.Refused("Only a pending move-out request can be withdrawn.");

        var emailed = NotifyMoveOut(pending.FlatNumber, pending.TenantName, pending.TenantUserId, "withdrawn", "The pending move-out request was withdrawn.", requestId, actor.Email);
        return NoticeSaved.Result("Move-out request withdrawn.", emailed);
    }

    public CommandResult ApproveMoveOut(int requestId, MoveOutDecisionRequest request)
    {
        var actor = _auth.GetCurrentUser();
        var refused = _ownerRule.Check(actor);
        if (refused != null) return refused;
        if (requestId <= 0) return CommandResult.Invalid("Enter a valid move-out request id.");
        if (request.DamageAmount < 0) return CommandResult.Invalid("Damage cannot be negative.");

        var pending = _occupancy.GetMoveOutRequest(requestId);
        if (pending == null) return CommandResult.Invalid("Move-out request was not found.");
        if (pending.Status != OccupancyStatuses.Pending)
            return CommandResult.Refused("Only a pending move-out request can be approved.");

        var stay = _stays.GetCurrentByFlatId(pending.FlatId);
        if (stay == null) return CommandResult.Refused("This flat has no current stay to close.");
        var moveOutDate = string.IsNullOrWhiteSpace(request.MoveOutDate) ? pending.MoveDate ?? "" : request.MoveOutDate;
        var invalidDate = _validator.ValidateMoveOutDate(moveOutDate, stay.MoveIn);
        if (invalidDate != null) return invalidDate;
        var building = _buildings.GetBuilding();
        if (building == null) return CommandResult.Refused("The building is not set up yet.");
        var future = _validator.RefuseFutureMoveOutApproval(moveOutDate, BuildingBillingCalendar.LocalDate(building, _clock.UtcNow));
        if (future != null) return future;
        OccupancyValidator.TryDate(moveOutDate, out var parsed);
        var damage = request.DamageAmount > 0
            ? _damagePosting.Create(stay.Id, request.DamageAmount, null, request.Note.Trim(), null, actor!.Id, Timestamp())
            : null;
        if (!_occupancy.CompleteApprovedMoveOut(
            stay.Id,
            requestId,
            _validator.FormatDate(parsed),
            damage,
            request.DamageAmount.ToString(System.Globalization.CultureInfo.InvariantCulture),
            request.Note.Trim(),
            Timestamp(),
            actor!.Email,
            out var damageId))
            return CommandResult.Refused("The stay or move-out request changed before approval could be saved.");
        if (damage != null)
            NotifyDamage(stay, request.DamageAmount, request.Note.Trim(), damageId, actor.Email);

        _audit.Insert(actor.Id, "MOVE_OUT_APPROVE", requestId, Timestamp(), actor.Email);
        var emailed = NotifyMoveOut(pending.FlatNumber, pending.TenantName, pending.TenantUserId, "approved", "The stay is closed. The previous statement remains available.", requestId, actor.Email);
        return NoticeSaved.Result("Move-out approved. The flat is vacant and the stay statement remains available.", emailed);
    }

    public CommandResult DeclineMoveOut(int requestId, MoveOutDecisionRequest request)
    {
        var actor = _auth.GetCurrentUser();
        var refused = _ownerRule.Check(actor);
        if (refused != null) return refused;
        if (string.IsNullOrWhiteSpace(request.Reason)) return CommandResult.Invalid("Add a brief reason before declining the move-out.");
        var pending = _occupancy.GetMoveOutRequest(requestId);
        if (!_occupancy.DeclineMoveOut(requestId, request.Reason.Trim(), Timestamp(), actor!.Email))
            return CommandResult.Refused("Only a pending move-out request can be declined.");
        var emailed = pending == null || NotifyMoveOut(pending.FlatNumber, pending.TenantName, pending.TenantUserId, "declined", request.Reason.Trim(), requestId, actor.Email);
        return NoticeSaved.Result("Move-out request declined.", emailed);
    }

    private IReadOnlyList<MoveOutRequestView> MoveOutRequestsFor(User actor)
    {
        if (actor.RoleId == RoleIds.Guard || actor.RoleId == RoleIds.Tenant) return [];
        int? requestedBy = actor.RoleId == RoleIds.Manager ? actor.Id : null;
        return _occupancy.GetMoveOutRequests(requestedBy).Select(ToMoveOutView).ToList();
    }

    private bool NotifyOccupancy(OccupancyApplication application, string action, string detail)
    {
        var subject = OccupancyNotice.Subject(application.FlatNumber, action);
        var body = OccupancyNotice.Body(application.FlatNumber, $"{application.TenantFirstName} {application.TenantLastName}".Trim(), action, detail);
        var sent = _notices.SendOwners(subject, body, application.RequestId, application.RequestedByEmail);
        sent &= _notices.SendUserId(application.TenantUserId, subject, body, application.RequestId, application.RequestedByEmail);
        sent &= _notices.SendAssigned(RoleIds.Manager, subject, body, application.RequestId, application.RequestedByEmail);
        return sent;
    }

    private bool NotifyDirectAssign(string flatNumber, User tenant, string reason)
    {
        var subject = OccupancyNotice.Subject(flatNumber, "assigned");
        var body = OccupancyNotice.Body(flatNumber, $"{tenant.FirstName} {tenant.LastName}".Trim(), "assigned", reason);
        var sent = _notices.SendOwners(subject, body, tenant.Id, tenant.Email);
        sent &= _notices.SendUser(tenant, subject, body, tenant.Id, tenant.Email);
        sent &= _notices.SendAssigned(RoleIds.Manager, subject, body, tenant.Id, tenant.Email);
        return sent;
    }

    private bool NotifyDamage(Stay stay, decimal amount, string note, int relatedId, string actorEmail)
    {
        var subject = MoneyNotice.Subject(stay.FlatNumber, "damage");
        var body = MoneyNotice.Body(stay.FlatNumber, stay.TenantName, "damage", amount, note);
        var sent = _notices.SendUserId(stay.TenantUserId, subject, body, relatedId, actorEmail);
        sent &= _notices.SendOwners(subject, body, relatedId, actorEmail);
        sent &= _notices.SendAssigned(RoleIds.Manager, subject, body, relatedId, actorEmail);
        return sent;
    }

    private bool NotifyMoveOut(string flatNumber, string tenantName, int tenantUserId, string action, string detail, int requestId, string actorEmail)
    {
        var subject = MoveOutNotice.Subject(flatNumber, action);
        var body = MoveOutNotice.Body(flatNumber, tenantName, action, detail);
        var sent = _notices.SendOwners(subject, body, requestId, actorEmail);
        sent &= _notices.SendUserId(tenantUserId, subject, body, requestId, actorEmail);
        sent &= _notices.SendAssigned(RoleIds.Manager, subject, body, requestId, actorEmail);
        return sent;
    }

    private static MoveOutRequestView ToMoveOutView(MoveOutRequest item) => new()
    {
        RequestId = item.RequestId,
        FlatId = item.FlatId,
        FlatNumber = item.FlatNumber,
        Floor = item.Floor,
        TenantName = item.TenantName,
        TenantEmail = item.TenantEmail,
        RequestedByEmail = item.RequestedByEmail,
        Status = item.Status,
        MoveDate = item.MoveDate,
        DamageAmount = item.DamageAmount,
        DecisionNote = item.DecisionNote,
        CreatedAt = item.CreatedAt
    };

    private CommandResult? RequireAssignedStaff(User actor, int buildingId)
    {
        if (actor.RoleId is not (RoleIds.Manager or RoleIds.Guard)) return null;
        return IsAssigned(buildingId, actor.Id, actor.RoleId)
            ? null
            : CommandResult.Refused("You are not assigned to this building.");
    }

    private bool IsAssigned(int buildingId, int userId, int roleId)
    {
        return _staff.GetAssignments(buildingId).Any(item => item.UserId == userId && item.RoleId == roleId);
    }

    private IReadOnlyList<AvailableFlatView> AvailableFlatsFor(User actor, int buildingId)
    {
        return actor.RoleId == RoleIds.Guard
            ? []
            : _occupancy.GetAvailableFlats(buildingId).Select(ToView).ToList();
    }

    private IReadOnlyList<VacantFlatView> VacantFlatsFor(User actor, int buildingId)
    {
        return actor.RoleId == RoleIds.Guard
            ? _occupancy.GetAvailableFlats(buildingId).Select(flat => new VacantFlatView
            {
                Floor = flat.Floor,
                Number = flat.Number
            }).ToList()
            : [];
    }

    private IReadOnlyList<OccupancyApplicationView> ApplicationsFor(User actor)
    {
        if (actor.RoleId == RoleIds.Guard) return [];
        int? tenantId = actor.RoleId == RoleIds.Tenant ? actor.Id : null;
        return _occupancy.GetApplications(tenantId, null).Select(ToView).ToList();
    }

    private IReadOnlyList<CurrentOccupancyView> CurrentOccupancyFor(User actor)
    {
        int? tenantId = actor.RoleId == RoleIds.Tenant ? actor.Id : null;
        var guardView = actor.RoleId == RoleIds.Guard;
        return _occupancy.GetCurrentOccupancy(tenantId).Select(item => ToView(item, guardView)).ToList();
    }

    private (User? User, CommandResult? Error) ResolveApplicant(User actor, string? tenantEmail)
    {
        if (actor.RoleId == RoleIds.Tenant)
        {
            if (!string.IsNullOrWhiteSpace(tenantEmail))
                return (null, CommandResult.Invalid("Tenants can request a flat only for their own account."));
            return ApplicantOrError(actor);
        }

        if (string.IsNullOrWhiteSpace(tenantEmail))
            return (null, CommandResult.Invalid("Enter the tenant's verified account email."));
        return ApplicantOrError(_users.GetByEmail(tenantEmail.Trim().ToLowerInvariant()));
    }

    private static (User? User, CommandResult? Error) ApplicantOrError(User? tenant)
    {
        if (tenant == null || tenant.RoleId != RoleIds.Tenant || !tenant.Verified)
            return (null, CommandResult.Invalid("A verified tenant account is required for this application."));
        return (tenant, null);
    }

    private CommandResult? RefuseIfStayOrPending(User tenant, int flatId, int buildingId)
    {
        if (_occupancy.HasCurrentStayForTenant(tenant.Id))
            return CommandResult.Refused("This tenant already has a current stay.");

        var flat = _buildings.GetFlat(flatId);
        if (flat == null || flat.BuildingId != buildingId)
            return CommandResult.Invalid("Choose a flat in this building.");
        if (_occupancy.HasCurrentStayForFlat(flat.Id))
            return CommandResult.Refused("This flat is already occupied.");
        if (_occupancy.HasPendingApplicationForTenant(tenant.Id))
            return CommandResult.Refused("This tenant already has a pending flat application.");
        return null;
    }

    private User? VerifiedTenant(string email)
    {
        var tenant = _users.GetByEmail(email.Trim().ToLowerInvariant());
        return tenant != null && tenant.RoleId == RoleIds.Tenant && tenant.Verified ? tenant : null;
    }

    private static CommandResult ApproveResult(OccupancyWriteResult result) => result switch
    {
        OccupancyWriteResult.Success => CommandResult.Success("Application approved and tenant assigned to the flat."),
        OccupancyWriteResult.NotFound => CommandResult.Invalid("Flat application was not found."),
        OccupancyWriteResult.NotPending => CommandResult.Refused("Only a pending application can be approved."),
        OccupancyWriteResult.FlatOccupied => CommandResult.Refused("This flat already has a current tenant."),
        OccupancyWriteResult.TenantAlreadyHasStay => CommandResult.Refused("This tenant already has a current stay."),
        OccupancyWriteResult.ApplicationNotVerified => CommandResult.Refused("Record a successful identity check before approving this application."),
        _ => CommandResult.Refused("The application could not be approved.")
    };

    private static CommandResult DirectAssignResult(OccupancyWriteResult result) => result switch
    {
        OccupancyWriteResult.Success => CommandResult.Success("Tenant assigned directly. The identity-check exception and reason were recorded."),
        OccupancyWriteResult.FlatOccupied => CommandResult.Refused("This flat already has a current tenant."),
        OccupancyWriteResult.TenantAlreadyHasStay => CommandResult.Refused("This tenant already has a current stay."),
        _ => CommandResult.Refused("The tenant could not be assigned to this flat.")
    };

    private string Timestamp() => _clock.UtcNow.ToString("O");

    private static AvailableFlatView ToView(Flat flat) => new()
    {
        Id = flat.Id,
        Floor = flat.Floor,
        Number = flat.Number,
        MonthlyRent = flat.MonthlyRent,
        Furnishing = flat.Furnishing,
        Description = flat.Description
    };

    private CurrentOccupancyView ToView(CurrentOccupancy occupancy, bool guardView)
    {
        if (guardView)
        {
            return new CurrentOccupancyView
            {
                FlatNumber = occupancy.FlatNumber,
                Floor = occupancy.Floor,
                TenantName = $"{occupancy.TenantFirstName} {occupancy.TenantLastName}".Trim(),
                TenantPhone = occupancy.TenantPhone
            };
        }

        var lastPayment = _ledger.GetLines(occupancy.StayId).LastOrDefault(line => line.Type == LedgerTypes.Payment);
        var lastComplaint = _complaints.GetLatestForStay(occupancy.StayId);
        return new CurrentOccupancyView
        {
            FlatNumber = occupancy.FlatNumber,
            Floor = occupancy.Floor,
            TenantName = $"{occupancy.TenantFirstName} {occupancy.TenantLastName}".Trim(),
            TenantEmail = occupancy.TenantEmail,
            TenantPhone = occupancy.TenantPhone,
            MoveIn = occupancy.MoveIn,
            LastPaymentDate = lastPayment?.PostedAt,
            LastComplaintAt = lastComplaint?.SubmittedAt,
            LastComplaintCategory = lastComplaint?.Category,
            LastComplaintStatus = lastComplaint?.Status
        };
    }

    private static OccupancyApplicationView ToView(OccupancyApplication application) => new()
    {
        RequestId = application.RequestId,
        FlatId = application.FlatId,
        FlatNumber = application.FlatNumber,
        Floor = application.Floor,
        TenantUserId = application.TenantUserId,
        TenantName = $"{application.TenantFirstName} {application.TenantLastName}".Trim(),
        TenantEmail = application.TenantEmail,
        TenantPhone = application.TenantPhone,
        RequestedByEmail = application.RequestedByEmail,
        Status = application.Status,
        CreatedAt = application.CreatedAt,
        DateOfBirth = application.DateOfBirth,
        Address = application.Address,
        EmergencyContactName = application.EmergencyContactName,
        EmergencyContactPhone = application.EmergencyContactPhone,
        Occupants = JsonSerializer.Deserialize<IReadOnlyList<OtherOccupantRequest>>(application.OccupantsJson) ?? [],
        Occupation = application.Occupation,
        RequestedMoveIn = application.RequestedMoveIn,
        NeededUntil = application.NeededUntil,
        IdentityStatus = application.IdentityStatus,
        IdentityCheckedAt = application.IdentityCheckedAt,
        IdentityCheckedBy = application.IdentityCheckedBy,
        IdentityNote = application.IdentityNote,
        DecisionNote = application.DecisionNote
    };
}
