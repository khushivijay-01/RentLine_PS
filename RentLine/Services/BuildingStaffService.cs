using RentLine.EmailTemplates;
using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Repositories;
using RentLine.Services.Interfaces;

namespace RentLine.Services;

public sealed class BuildingStaffService : IBuildingStaffService
{
    private readonly IBuildingRepository _buildings;
    private readonly IBuildingStaffRepository _staff;
    private readonly IUserRepository _users;
    private readonly IAuthService _auth;
    private readonly BuildingOwnerRule _ownerRule;
    private readonly NoticeDispatch _notices;
    private readonly IClock _clock;

    public BuildingStaffService(
        IBuildingRepository buildings,
        IBuildingStaffRepository staff,
        IUserRepository users,
        IAuthService auth,
        BuildingOwnerRule ownerRule,
        NoticeDispatch notices,
        IClock clock)
    {
        _buildings = buildings;
        _staff = staff;
        _users = users;
        _auth = auth;
        _ownerRule = ownerRule;
        _notices = notices;
        _clock = clock;
    }

    public BuildingStaffQueryResult GetStaff()
    {
        var refused = RequireOwner();
        if (refused != null) return BuildingStaffQueryResult.Fail(refused);

        var building = _buildings.GetBuilding();
        if (building == null) return BuildingStaffQueryResult.Many([]);

        var staff = _staff.GetAssignments(building.Id)
            .Select(assignment => _users.GetById(assignment.UserId))
            .Where(user => user != null)
            .Select(user => new BuildingStaffView
            {
                UserId = user!.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                Phone = user.Phone,
                RoleName = RoleNames.NameOf(user.RoleId)
            })
            .ToList();
        return BuildingStaffQueryResult.Many(staff);
    }

    public CommandResult AssignStaff(BuildingStaffRequest request)
    {
        var actor = _auth.GetCurrentUser();
        var refused = _ownerRule.Check(actor);
        if (refused != null) return refused;

        if (string.IsNullOrWhiteSpace(request.Email))
            return CommandResult.Invalid("Enter the verified manager or guard's email address.");

        var building = _buildings.GetBuilding();
        if (building == null) return CommandResult.Refused("Create the building before assigning staff.");

        var email = request.Email.Trim().ToLowerInvariant();
        var user = _users.GetByEmail(email);
        if (user == null || !user.Verified)
            return CommandResult.Invalid("No verified account exists for this email.");
        if (user.RoleId is not (RoleIds.Manager or RoleIds.Guard))
            return CommandResult.Invalid("Only a manager or guard can be assigned to the building.");

        var now = _clock.UtcNow.ToString("O");
        var inserted = _staff.InsertAssignment(new BuildingStaff
        {
            BuildingId = building.Id,
            UserId = user.Id,
            RoleId = user.RoleId,
            CreatedAt = now,
            ModifiedAt = now,
            CreatedBy = actor!.Email,
            ModifiedBy = actor.Email
        });
        if (!inserted) return CommandResult.Invalid("This user is already assigned to the building.");
        var emailed = _notices.SendUser(
            user,
            AccountNotice.Subject("staff assigned"),
            AccountNotice.Body($"{user.FirstName} {user.LastName}".Trim(), "staff assigned", "You were assigned to the building."),
            user.Id,
            actor!.Email);
        emailed &= _notices.SendOwners(
            AccountNotice.Subject("staff assigned"),
            AccountNotice.Body($"{user.FirstName} {user.LastName}".Trim(), "staff assigned", $"{RoleNames.NameOf(user.RoleId)} assigned to the building."),
            user.Id,
            actor.Email);
        return NoticeSaved.Result($"{RoleNames.NameOf(user.RoleId)} assigned to the building.", emailed);
    }

    public CommandResult RemoveStaff(int userId)
    {
        var actor = _auth.GetCurrentUser();
        var refused = _ownerRule.Check(actor);
        if (refused != null) return refused;
        if (userId <= 0) return CommandResult.Invalid("Enter a valid user id.");

        var building = _buildings.GetBuilding();
        if (building == null) return CommandResult.Invalid("Building was not found.");
        if (!_staff.AssignmentExists(building.Id, userId))
            return CommandResult.Invalid("This user is not assigned to the building.");

        var user = _users.GetById(userId);
        _staff.DeleteAssignment(building.Id, userId);
        var emailed = _notices.SendUser(
            user,
            AccountNotice.Subject("staff removed"),
            AccountNotice.Body(user == null ? "Staff" : $"{user.FirstName} {user.LastName}".Trim(), "staff removed", "Building staff access was removed."),
            userId,
            actor!.Email);
        emailed &= _notices.SendOwners(
            AccountNotice.Subject("staff removed"),
            AccountNotice.Body(user == null ? "Staff" : $"{user.FirstName} {user.LastName}".Trim(), "staff removed", "Building staff access was removed."),
            userId,
            actor.Email);
        return NoticeSaved.Result("Staff access removed from the building.", emailed);
    }

    private CommandResult? RequireOwner() => _ownerRule.Check(_auth.GetCurrentUser());
}
