using RentLine.Entities;

namespace RentLine.Services.Interfaces;

public interface IPaymentAllocation
{
    decimal OpenAmount(LedgerLine charge, IReadOnlyList<LedgerLine> lines);
}
