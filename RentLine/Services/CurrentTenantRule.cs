using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Models;

namespace RentLine.Services;

public sealed class CurrentTenantRule : AccessRule
{
    public override CommandResult? Check(User? actor)
    {
        var login = RequireLogin(actor, "Log in to use this stay.");
        if (login != null) return login;
        return actor!.RoleId == RoleIds.Tenant ? null : Refuse("Only the current tenant can do this for their flat.");
    }
}
