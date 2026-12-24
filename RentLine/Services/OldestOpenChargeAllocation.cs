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
        lines.Where(line => line.Type is LedgerTypes.Charge or LedgerTypes.LateFee or LedgerTypes.Damage)
            .OrderBy(line => line.PostedAt)
            .ThenBy(line => line.Id)
            .ToList();

    private static decimal CreditAvailable(IReadOnlyList<LedgerLine> lines) =>
        lines.Where(line => line.Type is LedgerTypes.Payment or LedgerTypes.DepositApplied || (line.Type == LedgerTypes.Adjustment && line.Amount < 0))
            .Sum(line => Math.Abs(line.Amount));
}
