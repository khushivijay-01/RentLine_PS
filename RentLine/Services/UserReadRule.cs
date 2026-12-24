using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Models;

namespace RentLine.Services;

public sealed class UserReadRule
{
    public CommandResult? Check(User? actor, int userId)
    {
        if (actor == null)
        {
            return CommandResult.Refused("Log in to continue.");
        }

        if (actor.RoleId != RoleIds.Owner && actor.Id != userId)
        {
            return CommandResult.Refused("You can read only your own account.");
        }

        return null;
    }
}
