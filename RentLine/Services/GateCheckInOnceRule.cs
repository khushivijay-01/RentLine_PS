using RentLine.Models;

namespace RentLine.Services;

public sealed class GateCheckInOnceRule
{
    public CommandResult? Check(bool alreadyCheckedIn)
    {
        return alreadyCheckedIn
            ? CommandResult.Refused("This visitor has already checked in for this approval.")
            : null;
    }
}
