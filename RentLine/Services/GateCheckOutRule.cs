using RentLine.Models;

namespace RentLine.Services;

public sealed class GateCheckOutRule
{
    public CommandResult? Check(bool checkedIn, bool inside)
    {
        if (!checkedIn) return CommandResult.Refused("Check in this visitor before check-out.");
        return inside ? null : CommandResult.Refused("This visitor is already checked out.");
    }
}
