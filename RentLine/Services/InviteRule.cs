using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Models;

namespace RentLine.Services;

public sealed class InviteRule
{
    public CommandResult? Check(User? actor, int newRoleId)
    {
        if (actor == null)
        {
            return CommandResult.Refused("Log in to invite a user.");
        }

        if (!RoleIds.IsKnown(newRoleId))
        {
            return CommandResult.Invalid("Role must be OWNER, MANAGER, GUARD, or TENANT.");
        }

        if (actor.RoleId == RoleIds.Owner)
        {
            return null;
        }

        if (actor.RoleId != RoleIds.Manager)
        {
            return CommandResult.Refused("Only the owner or a manager can invite a user.");
        }

        if (!RoleIds.IsBelowManager(newRoleId))
        {
            return CommandResult.Refused("A manager can invite only Guard and Tenant.");
        }

        return null;
    }
}
