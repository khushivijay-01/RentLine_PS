using System.Text.Json;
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
            CurrentOccupancyFor(actor!));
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

        var invalid = _validator.ValidateApplication(request, _clock.UtcNow);
        if (invalid != null) return invalid;

        var tenant = ResolveApplicant(actor, request.TenantEmail);
        if (tenant.Error != null) return tenant.Error;

        var occupancyRefused = RefuseIfStayOrPending(tenant.User!, request.FlatId, building.Id);
        if (occupancyRefused != null) return occupancyRefused;

        _occupancy.InsertApplication(
            request.FlatId,
            tenant.User!.Id,
            actor.Id,
            request,
            JsonSerializer.Serialize(request.Occupants),
            Timestamp(),
            actor.Email);
        return CommandResult.Success("Flat application sent to the owner for identity review and approval.");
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

        return CommandResult.Success(request.Verified
            ? "Identity check recorded. The owner can now decide this application."
            : "Identity check recorded as unsuccessful. The owner can decline this application.");
    }

    public CommandResult ApproveApplication(int requestId, OccupancyDecisionRequest request)
    {
        var actor = _auth.GetCurrentUser();
        var refused = _ownerRule.Check(actor);
        if (refused != null) return refused;
        if (requestId <= 0) return CommandResult.Invalid("Enter a valid application id.");

        var invalidDate = _validator.ValidateMoveInDate(request.MoveInDate, _clock.UtcNow);
        if (invalidDate != null) return invalidDate;

        _validator.TryMoveInDate(request.MoveInDate, _clock.UtcNow, out var parsedMoveInDate);
        var result = _occupancy.ApproveApplication(requestId, _validator.FormatDate(parsedMoveInDate), Timestamp(), actor!.Email);
        return ApproveResult(result);
    }

    public CommandResult DeclineApplication(int requestId, OccupancyDecisionRequest request)
    {
        var actor = _auth.GetCurrentUser();
        var refused = _ownerRule.Check(actor);
        if (refused != null) return refused;
        if (requestId <= 0) return CommandResult.Invalid("Enter a valid application id.");

        var invalid = _validator.ValidateDeclineReason(request.Reason);
        if (invalid != null) return invalid;
        if (!_occupancy.DeclineApplication(requestId, request.Reason, Timestamp(), actor!.Email))
            return CommandResult.Refused("Only a pending flat application can be declined.");
        return CommandResult.Success("Flat application declined.");
    }

    public CommandResult DirectAssign(DirectTenantAssignmentRequest request)
    {
        var actor = _auth.GetCurrentUser();
        var refused = _ownerRule.Check(actor);
        if (refused != null) return refused;

        var building = _buildings.GetBuilding();
        if (building == null) return CommandResult.Refused("The building is not set up yet.");

        var invalid = _validator.ValidateDirectAssignment(request, _clock.UtcNow);
        if (invalid != null) return invalid;

        var flat = _buildings.GetFlat(request.FlatId);
        if (flat == null || flat.BuildingId != building.Id)
            return CommandResult.Invalid("Choose a flat in this building.");

        var tenant = VerifiedTenant(request.TenantEmail);
        if (tenant == null)
            return CommandResult.Invalid("A verified tenant account is required for assignment.");

        _validator.TryMoveInDate(request.MoveInDate, _clock.UtcNow, out var parsedMoveInDate);
        var result = _occupancy.DirectAssign(
            flat.Id,
            tenant.Id,
            actor!.Id,
            _validator.FormatDate(parsedMoveInDate),
            request.Reason,
            Timestamp(),
            actor.Email);
        return DirectAssignResult(result);
    }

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

    private IReadOnlyList<OccupancyApplicationView> ApplicationsFor(User actor)
    {
        if (actor.RoleId == RoleIds.Guard) return [];
        int? tenantId = actor.RoleId == RoleIds.Tenant ? actor.Id : null;
        return _occupancy.GetApplications(tenantId, null).Select(ToView).ToList();
    }

    private IReadOnlyList<CurrentOccupancyView> CurrentOccupancyFor(User actor)
    {
        int? tenantId = actor.RoleId == RoleIds.Tenant ? actor.Id : null;
        return _occupancy.GetCurrentOccupancy(tenantId).Select(ToView).ToList();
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
        if (_occupancy.HasPendingApplication(flat.Id, tenant.Id))
            return CommandResult.Refused("This tenant already has a pending application for this flat.");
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
        MonthlyRent = flat.MonthlyRent
    };

    private static CurrentOccupancyView ToView(CurrentOccupancy occupancy) => new()
    {
        FlatNumber = occupancy.FlatNumber,
        Floor = occupancy.Floor,
        TenantName = $"{occupancy.TenantFirstName} {occupancy.TenantLastName}".Trim()
    };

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
