using RentLine.Models;

namespace RentLine.Services;

public sealed class WorkerCheckInRule
{
    public CommandResult? Check(bool assignedToday)
    {
        return assignedToday
            ? null
            : CommandResult.Refused("A worker can check in only when a repair is assigned for that flat today.");
    }
}
