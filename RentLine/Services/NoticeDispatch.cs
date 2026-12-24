using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Repositories;

namespace RentLine.Services;

public sealed class NoticeDispatch
{
    private readonly NoticeSender _notices;
    private readonly IUserRepository _users;
    private readonly IBuildingRepository _buildings;
    private readonly IBuildingStaffRepository _staff;

    public NoticeDispatch(
        NoticeSender notices,
        IUserRepository users,
        IBuildingRepository buildings,
        IBuildingStaffRepository staff)
    {
        _notices = notices;
        _users = users;
        _buildings = buildings;
        _staff = staff;
    }

    public bool SendUser(User? user, string subject, string body, int relatedId, string actorEmail)
    {
        if (user == null || !user.Verified) return true;
        return _notices.SendNotice(user, subject, body, relatedId, actorEmail);
    }

    public bool SendUserId(int userId, string subject, string body, int relatedId, string actorEmail) =>
        SendUser(_users.GetById(userId), subject, body, relatedId, actorEmail);

    public bool SendOwners(string subject, string body, int relatedId, string actorEmail)
    {
        var sent = true;
        foreach (var owner in _users.GetAll().Where(user => user.RoleId == RoleIds.Owner && user.Verified))
            sent &= SendUser(owner, subject, body, relatedId, actorEmail);
        return sent;
    }

    public bool SendAssigned(int roleId, string subject, string body, int relatedId, string actorEmail)
    {
        var building = _buildings.GetBuilding();
        if (building == null) return true;
        var sent = true;
        foreach (var assignment in _staff.GetAssignments(building.Id).Where(item => item.RoleId == roleId))
            sent &= SendUserId(assignment.UserId, subject, body, relatedId, actorEmail);
        return sent;
    }
}
