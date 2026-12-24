namespace RentLine.Helpers;

public static class OccupancyLimits
{
    public const int MaximumNoteLength = 500;
    public const int MaximumNameLength = 120;
    public const int MaximumRelationshipLength = 60;
    public const int MaximumOccupantCount = 10;
    public const int MinimumOccupantAge = 0;
    public const int MaximumOccupantAge = 120;
    public const string DateFormat = "yyyy-MM-dd";
    public const string StayDateNotDecided = "NOT_DECIDED";
    public const string NotDecided = StayDateNotDecided;

    public static string NormalizeStayDate(string? value)
    {
        var trimmed = value?.Trim() ?? "";
        return string.Equals(trimmed, StayDateNotDecided, StringComparison.OrdinalIgnoreCase) ? StayDateNotDecided : trimmed;
    }
}
