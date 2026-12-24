using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Services.Interfaces;

namespace RentLine.Services;

public sealed class BuildingLateFeeRule : ILateFeeRule
{
    public bool IsDue(Building building, LedgerLine charge, string moveIn, DateTime today)
    {
        if (!BuildingBillingCalendar.TryGetDueDate(charge.Period, moveIn, out var dueDate)) return false;
        var lastGraceDay = dueDate.AddDays(building.GraceDays);
        return BuildingBillingCalendar.LocalDate(building, today) > lastGraceDay;
    }

    public decimal Amount(Building building, decimal openBalance)
    {
        if (building.FeeType == BuildingLimits.FeeTypePercent)
            return Math.Round(openBalance * building.FeeAmount / 100m, 2, MidpointRounding.AwayFromZero);
        return building.FeeAmount;
    }
}
