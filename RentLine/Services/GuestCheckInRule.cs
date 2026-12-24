using RentLine.Entities;
using RentLine.Models;

namespace RentLine.Services;

public sealed class GuestCheckInRule
{
    public CommandResult? Check(GuestApproval? approval)
    {
        return approval == null
            ? CommandResult.Refused("This guest is not approved for that flat on this date.")
            : null;
    }
}
