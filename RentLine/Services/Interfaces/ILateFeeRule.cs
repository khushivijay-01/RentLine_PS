using RentLine.Entities;

namespace RentLine.Services.Interfaces;

public interface ILateFeeRule
{
    bool IsDue(Building building, LedgerLine charge, string moveIn, DateTime today);
    decimal Amount(Building building, decimal openBalance);
}
