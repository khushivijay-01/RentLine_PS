using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Services.Interfaces;

namespace RentLine.Services;

public sealed class DepositAppliedPosting : ILedgerPosting
{
    public LedgerLine Create(int stayId, decimal amount, string? period, string? reason, int? chargeLineId, int postedByUserId, string postedAt) =>
        new(0, stayId, LedgerTypes.DepositApplied, -Math.Abs(amount), period, reason, chargeLineId, postedByUserId, postedAt);
}
