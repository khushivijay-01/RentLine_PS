using RentLine.Entities;
using RentLine.Helpers;

namespace RentLine.Services;

public sealed class GateVisit
{
    public bool CheckedIn { get; }
    public bool CheckedOut { get; }
    public bool Inside { get; }

    private GateVisit(bool checkedIn, bool checkedOut, bool inside)
    {
        CheckedIn = checkedIn;
        CheckedOut = checkedOut;
        Inside = inside;
    }

    public static GateVisit For(
        IReadOnlyList<GateEntry> entries,
        string flatNumber,
        string name,
        string kind,
        string date)
    {
        var dayEntries = entries
            .Where(entry =>
                entry.FlatNumber == flatNumber
                && entry.Kind == kind
                && string.Equals(entry.PersonName, name, StringComparison.OrdinalIgnoreCase)
                && entry.EnteredAt.StartsWith(date, StringComparison.Ordinal))
            .ToList();
        var checkedIn = dayEntries.Any(entry => entry.Direction == GateKinds.In);
        var checkedOut = dayEntries.Any(entry => entry.Direction == GateKinds.Out);
        var inside = dayEntries.FirstOrDefault()?.Direction == GateKinds.In;
        return new GateVisit(checkedIn, checkedOut, inside);
    }

    public static string Status(string approvalDate, string today, GateVisit visit)
    {
        if (string.CompareOrdinal(approvalDate, today) < 0) return GateVisitStatuses.Outdated;
        if (string.CompareOrdinal(approvalDate, today) > 0) return GateVisitStatuses.Upcoming;
        if (visit.Inside) return GateVisitStatuses.Inside;
        if (visit.CheckedOut) return GateVisitStatuses.Left;
        return GateVisitStatuses.Outside;
    }
}
