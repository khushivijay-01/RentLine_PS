using RentLine.Entities;
using RentLine.Models;

namespace RentLine.Services;

public sealed class BuildingFlatQuery
{
    public CommandResult? ValidateDates(string? createdFrom, string? createdTo, out DateTime? from, out DateTime? to)
    {
        from = null;
        to = null;
        if (!TryDate(createdFrom, out from) || !TryDate(createdTo, out to))
        {
            return CommandResult.Invalid("Enter valid created date filters.");
        }

        if (from.HasValue && to.HasValue && from.Value > to.Value)
        {
            return CommandResult.Invalid("Created from date must be on or before created to date.");
        }

        return null;
    }

    public IReadOnlyList<Flat> Apply(
        IReadOnlyList<Flat> flats,
        string? search,
        DateTime? createdFrom,
        DateTime? createdTo,
        string? sort)
    {
        IEnumerable<Flat> filtered = flats;
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            filtered = filtered.Where(flat =>
                flat.Number.Contains(term, StringComparison.OrdinalIgnoreCase)
                || flat.Floor.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        if (createdFrom.HasValue)
        {
            filtered = filtered.Where(flat => DateValue(flat.CreatedAt).Date >= createdFrom.Value.Date);
        }

        if (createdTo.HasValue)
        {
            filtered = filtered.Where(flat => DateValue(flat.CreatedAt).Date <= createdTo.Value.Date);
        }

        filtered = sort?.ToLowerInvariant() switch
        {
            "newest" => filtered.OrderByDescending(flat => flat.CreatedAt),
            "oldest" => filtered.OrderBy(flat => flat.CreatedAt),
            "rent-low" => filtered.OrderBy(flat => flat.MonthlyRent),
            "rent-high" => filtered.OrderByDescending(flat => flat.MonthlyRent),
            _ => filtered.OrderBy(flat => flat.Floor, StringComparer.OrdinalIgnoreCase)
                .ThenBy(flat => flat.Number, StringComparer.OrdinalIgnoreCase)
        };

        return filtered.ToList();
    }

    private static bool TryDate(string? value, out DateTime? date)
    {
        date = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        if (!DateTime.TryParse(
            value,
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.AssumeUniversal,
            out var parsed))
        {
            return false;
        }

        date = parsed.Date;
        return true;
    }

    private static DateTime DateValue(string value) =>
        DateTime.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
}
