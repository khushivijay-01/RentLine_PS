using RentLine.Entities;
using RentLine.Models;

namespace RentLine.Services;

public sealed class UserUpdateRule
{
    public CommandResult? Check(User? actor, int userId)
    {
        if (actor == null)
        {
            return CommandResult.Refused("Log in to continue.");
        }

        if (actor.Id != userId)
        {
            return CommandResult.Refused("You can update only your own profile.");
        }

        return null;
    }
}
