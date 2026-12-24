using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Models;

namespace RentLine.Services;

public sealed class StayAccessRule
{
    public CommandResult? Check(User? actor, Stay stay)
    {
        if (actor == null) return CommandResult.Refused("Log in to view this stay.");
        if (actor.RoleId == RoleIds.Guard)
            return CommandResult.Refused("A guard cannot see rent, charges, payments, deposits, or balances.");
        if (actor.RoleId is RoleIds.Owner or RoleIds.Manager) return null;
        if (actor.RoleId == RoleIds.Tenant && stay.TenantUserId == actor.Id) return null;
        return CommandResult.Refused("You can view only your own stay.");
    }
}
