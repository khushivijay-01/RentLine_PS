using System.Globalization;
using RentLine.Entities;
using RentLine.Helpers;

namespace RentLine.Services;

public static class BuildingBillingCalendar
{
    public static bool IsValidTimeZone(string timeZoneId)
    {
        try
        {
            _ = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
            return true;
        }
        catch (TimeZoneNotFoundException)
        {
            return false;
        }
        catch (InvalidTimeZoneException)
        {
            return false;
        }
    }

    public static DateTime LocalDate(Building building, DateTime utcNow)
    {
        var utc = utcNow.Kind == DateTimeKind.Utc
            ? utcNow
            : DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(building.TimeZone);
        return TimeZoneInfo.ConvertTimeFromUtc(utc, timeZone).Date;
    }

    public static string LocalDateText(Building building, DateTime utcNow) =>
        LocalDate(building, utcNow).ToString(LedgerLimits.DateFormat, CultureInfo.InvariantCulture);

    public static DateTime LocalDayStartUtc(Building building, DateOnly localDate)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(building.TimeZone);
        var localStart = DateTime.SpecifyKind(localDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(localStart, timeZone);
    }

    public static bool TryGetDueDate(string? period, string? moveIn, out DateTime dueDate)
    {
        dueDate = default;
        if (!TryParsePeriodStart(period, out var periodStart)) return false;
        if (!TryParseMoveIn(moveIn, out var moveInDate)) return false;

        var dueMonth = periodStart.AddMonths(1);
        var day = Math.Min(moveInDate.Day, DateTime.DaysInMonth(dueMonth.Year, dueMonth.Month));
        dueDate = new DateTime(dueMonth.Year, dueMonth.Month, day);
        return true;
    }

    public static int DueDayOfStay(string? moveIn) =>
        TryParseMoveIn(moveIn, out var moveInDate) ? moveInDate.Day : 0;

    public static bool StayWasOccupiedInPeriod(string? moveIn, string? period)
    {
        if (!TryParsePeriodStart(period, out var periodStart)) return false;
        if (!TryParseMoveIn(moveIn, out var moveInDate)) return false;
        var periodEnd = periodStart.AddMonths(1).AddDays(-1);
        return moveInDate.Date <= periodEnd;
    }

    private static bool TryParsePeriodStart(string? period, out DateTime periodStart)
    {
        periodStart = default;
        return !string.IsNullOrWhiteSpace(period)
            && DateTime.TryParseExact(
                $"{period}-01",
                LedgerLimits.DateFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out periodStart);
    }

    private static bool TryParseMoveIn(string? moveIn, out DateTime moveInDate)
    {
        moveInDate = default;
        return !string.IsNullOrWhiteSpace(moveIn)
            && DateTime.TryParseExact(
                moveIn,
                LedgerLimits.DateFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out moveInDate);
    }
}
