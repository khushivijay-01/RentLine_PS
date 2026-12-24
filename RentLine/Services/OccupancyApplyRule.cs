using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Models;

namespace RentLine.Services;

public sealed class OccupancyApplyRule : AccessRule
{
    public override CommandResult? Check(User? actor)
    {
        var login = RequireLogin(actor, "Log in before requesting a flat.");
        if (login != null) return login;
        return actor!.RoleId is RoleIds.Tenant or RoleIds.Manager
            ? null
            : Refuse("Only a tenant or assigned manager can request a flat.");
    }
}
