using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Services.Interfaces;

namespace RentLine.Services;

public sealed class OldestOpenChargeAllocation : IPaymentAllocation
{
    public decimal OpenAmount(LedgerLine charge, IReadOnlyList<LedgerLine> lines)
    {
        var remainingCredit = CreditAvailable(lines);
        foreach (var item in OpenItems(lines))
        {
            var open = Math.Max(0, item.Amount);
            var applied = Math.Min(open, remainingCredit);
            remainingCredit -= applied;
            if (item.Id == charge.Id) return open - applied;
        }

        return Math.Max(0, charge.Amount);
    }

    public IReadOnlyList<LedgerLine> OpenItems(IReadOnlyList<LedgerLine> lines) =>
        OpenOfType(lines, LedgerTypes.Charge)
            .Concat(OpenOfType(lines, LedgerTypes.LateFee))
            .Concat(OpenOfType(lines, LedgerTypes.Damage))
            .ToList();

    private static IEnumerable<LedgerLine> OpenOfType(IReadOnlyList<LedgerLine> lines, string type) =>
        lines.Where(line => line.Type == type)
            .OrderBy(line => line.PostedAt)
            .ThenBy(line => line.Id);

    private static decimal CreditAvailable(IReadOnlyList<LedgerLine> lines) =>
        lines.Where(line => line.Type is LedgerTypes.Payment or LedgerTypes.DepositApplied || (line.Type == LedgerTypes.Adjustment && line.Amount < 0))
            .Sum(line => Math.Abs(line.Amount));
}
