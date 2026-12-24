using RentLine.Entities;

namespace RentLine.Services.Interfaces;

public interface ILedgerPosting
{
    LedgerLine Create(int stayId, decimal amount, string? period, string? reason, int? chargeLineId, int postedByUserId, string postedAt);
}
