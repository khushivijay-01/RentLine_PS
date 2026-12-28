using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Models;

namespace RentLine.Services;

public sealed class BuildingOwnerRule : AccessRule
{
    public override CommandResult? Check(User? actor)
    {
        var login = RequireLogin(actor, "Log in to manage the building.");
        if (login != null) return login;
        return actor!.RoleId == RoleIds.Owner ? null : Refuse("Only the owner can manage the building and flats.");
    }
}
