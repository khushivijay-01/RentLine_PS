using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Models;

namespace RentLine.Services;

public sealed class RoleChangeRule
{
    public CommandResult? Check(User actor, User target, int newRoleId, int ownerCount)
    {
        if (!RoleIds.IsKnown(newRoleId))
        {
            return CommandResult.Invalid("Role must be OWNER, MANAGER, GUARD, or TENANT.");
        }

        if (actor.RoleId == RoleIds.Owner)
        {
            return CheckLastOwner(target, newRoleId, ownerCount);
        }

        if (actor.RoleId != RoleIds.Manager)
        {
            return CommandResult.Refused("Only the owner or a manager can change a role.");
        }

        return CheckManagerChange(target.RoleId, newRoleId);
    }

    private static CommandResult? CheckLastOwner(User target, int newRoleId, int ownerCount)
    {
        if (target.RoleId == RoleIds.Owner && newRoleId != RoleIds.Owner && ownerCount <= 1)
        {
            return CommandResult.Refused("The last owner cannot lose the owner role.");
        }

        return null;
    }

    private static CommandResult? CheckManagerChange(int targetRoleId, int newRoleId)
    {
        if (!RoleIds.IsBelowManager(targetRoleId))
        {
            return CommandResult.Refused("A manager can change roles only for people below them.");
        }

        if (!RoleIds.IsBelowManager(newRoleId))
        {
            return CommandResult.Refused("A manager cannot assign the owner or manager role.");
        }

        return null;
    }
}
