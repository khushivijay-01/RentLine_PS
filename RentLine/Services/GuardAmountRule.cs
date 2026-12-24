using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Models;

namespace RentLine.Services;

public sealed class GuardAmountRule : AccessRule
{
    public override CommandResult? Check(User? actor)
    {
        var login = RequireLogin(actor, "Log in to view amounts.");
        if (login != null) return login;
        return actor!.RoleId == RoleIds.Guard
            ? Refuse("A guard cannot see rent, charges, payments, deposits, or balances.")
            : null;
    }
}
