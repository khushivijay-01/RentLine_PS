using RentLine.Models;

namespace RentLine.Services;

public sealed class GateApprovalDateRule
{
    public CommandResult? Check(string approvalDate, string today)
    {
        if (approvalDate == today) return null;
        return string.CompareOrdinal(approvalDate, today) < 0
            ? Outdated()
            : CommandResult.Refused("This approval is not for today.");
    }

    public CommandResult Outdated() => CommandResult.Refused("This approval is outdated.");
}
