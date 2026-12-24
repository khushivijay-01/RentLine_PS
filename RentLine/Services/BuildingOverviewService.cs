using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Repositories;
using RentLine.Services.Interfaces;

namespace RentLine.Services;

public sealed class BuildingOverviewService : IBuildingOverviewService
{
    private readonly IBuildingRepository _buildings;
    private readonly IBuildingStaffRepository _staff;
    private readonly IUserRepository _users;
    private readonly IAuthService _auth;

    public BuildingOverviewService(
        IBuildingRepository buildings,
        IBuildingStaffRepository staff,
        IUserRepository users,
        IAuthService auth)
    {
        _buildings = buildings;
        _staff = staff;
        _users = users;
        _auth = auth;
    }

    public BuildingOverviewResult Get()
    {
        var actor = _auth.GetCurrentUser();
        if (actor == null) return BuildingOverviewResult.Fail(CommandResult.Refused("Log in to view the building overview."));

        var building = _buildings.GetBuilding();
        if (building == null) return BuildingOverviewResult.Success(null);

        var assignmentRefused = RequireAssignedStaff(actor, building.Id);
        if (assignmentRefused != null) return BuildingOverviewResult.Fail(assignmentRefused);

        var flats = _buildings.GetFlats(building.Id);
        var hideFee = actor.RoleId == RoleIds.Guard;
        return BuildingOverviewResult.Success(new BuildingOverviewView
        {
            Name = building.Name,
            TimeZone = building.TimeZone,
            DueDay = building.DueDay,
            GraceDays = building.GraceDays,
            FeeType = hideFee ? null : building.FeeType,
            FeeAmount = hideFee ? null : building.FeeAmount,
            FloorCount = flats.Select(flat => flat.Floor.Trim().ToLowerInvariant()).Where(floor => floor.Length > 0).Distinct().Count(),
            FlatCount = flats.Count,
            Contacts = ContactsFor(building.Id)
        });
    }

    private CommandResult? RequireAssignedStaff(User actor, int buildingId)
    {
        if (actor.RoleId is not (RoleIds.Manager or RoleIds.Guard)) return null;
        return _staff.GetAssignments(buildingId).Any(item => item.UserId == actor.Id && item.RoleId == actor.RoleId)
            ? null
            : CommandResult.Refused("You are not assigned to this building.");
    }

    private IReadOnlyList<BuildingContactView> ContactsFor(int buildingId)
    {
        var contacts = _users.GetAll()
            .Where(user => user.RoleId == RoleIds.Owner && user.Verified)
            .Select(ToContact)
            .ToList();

        foreach (var assignment in _staff.GetAssignments(buildingId))
        {
            var user = _users.GetById(assignment.UserId);
            if (user == null || !user.Verified) continue;
            contacts.Add(ToContact(user));
        }

        return contacts;
    }

    private static BuildingContactView ToContact(User user) => new()
    {
        RoleName = RoleNames.NameOf(user.RoleId),
        FirstName = user.FirstName,
        LastName = user.LastName,
        Email = user.Email,
        Phone = user.Phone
    };
}
