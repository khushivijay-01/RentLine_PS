using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Models;

namespace RentLine.Services;

public sealed class UserDeleteRule
{
    public CommandResult? Check(User? actor, User target, int ownerCount)
    {
        if (!CanDelete(actor, target))
        {
            return CommandResult.Refused("Only the owner can delete a verified account.");
        }

        if (IsLastVerifiedOwner(target, ownerCount))
        {
            return CommandResult.Refused("The last owner cannot be deleted.");
        }

        return null;
    }

    private static bool CanDelete(User? actor, User target)
    {
        if (actor?.RoleId == RoleIds.Owner)
        {
            return true;
        }

        return !target.Verified;
    }

    private static bool IsLastVerifiedOwner(User target, int ownerCount) =>
        target.RoleId == RoleIds.Owner && target.Verified && ownerCount <= 1;
}
