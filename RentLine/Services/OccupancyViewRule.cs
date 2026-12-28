using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Models;

namespace RentLine.Services;

public sealed class OccupancyViewRule : AccessRule
{
    public override CommandResult? Check(User? actor)
    {
        var login = RequireLogin(actor, "Log in to view occupancy.");
        if (login != null) return login;
        return RoleIds.IsKnown(actor!.RoleId) ? null : Refuse("This role cannot view occupancy.");
    }
}
