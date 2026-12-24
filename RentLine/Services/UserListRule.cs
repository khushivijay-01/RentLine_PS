using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Models;

namespace RentLine.Services;

public sealed class UserListRule : AccessRule
{
    public override CommandResult? Check(User? actor)
    {
        var login = RequireLogin(actor, "Log in to continue.");
        if (login != null)
        {
            return login;
        }

        if (actor!.RoleId != RoleIds.Owner && actor.RoleId != RoleIds.Manager)
        {
            return Refuse("Only the owner or manager can list users.");
        }

        return null;
    }
}
