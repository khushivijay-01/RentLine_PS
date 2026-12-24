using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Models;

namespace RentLine.Services;

public sealed class ComplaintCloseRule
{
    public CommandResult? Check(Repair? repair)
    {
        if (repair == null) return null;
        if (repair.Status == RepairStatuses.Confirmed) return null;
        return CommandResult.Refused("Close this complaint after the tenant confirms the repair.");
    }
}
