using RentLine.Entities;
using RentLine.Helpers;

namespace RentLine.Services;

public static class LedgerMath
{
    public static decimal Balance(IReadOnlyList<LedgerLine> lines) =>
        lines.Where(line => line.Type != LedgerTypes.DepositCollected).Sum(line => line.Amount);

    public static decimal LateFeeTotal(IReadOnlyList<LedgerLine> lines) =>
        lines.Where(line => line.Type == LedgerTypes.LateFee).Sum(line => line.Amount);

    public static string? LastPaymentMethod(IReadOnlyList<LedgerLine> lines) =>
        lines.LastOrDefault(line => line.Type == LedgerTypes.Payment)?.Reason;

    public static string? LastPaymentDate(IReadOnlyList<LedgerLine> lines) =>
        lines.LastOrDefault(line => line.Type == LedgerTypes.Payment)?.PostedAt;
}
