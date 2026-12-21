using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Models;

namespace RentLine.Services;

public sealed class UserListRule
{
    public CommandResult? Check(User? actor)
    {
        if (actor == null)
        {
            return CommandResult.Refused("Log in to continue.");
        }

        if (actor.RoleId != RoleIds.Owner && actor.RoleId != RoleIds.Manager)
        {
            return CommandResult.Refused("Only the owner or manager can list users.");
        }

        return null;
    }
}
