namespace RentLine.Helpers;

public static class ComplaintCategories
{
    public const string Maintenance = "MAINTENANCE";
    public const string Noise = "NOISE";
    public const string Security = "SECURITY";
    public const string Cleanliness = "CLEANLINESS";
    public const string Other = "OTHER";
    public const string Open = "OPEN";
    public const string Linked = "LINKED";
    public const string InProgress = "IN_PROGRESS";
    public const string Closed = "CLOSED";
    public const int DuplicateWindowDays = 7;

    public static bool IsKnown(string category) =>
        category is Maintenance or Noise or Security or Cleanliness or Other;

    public static bool IsOpen(string status) =>
        status is Open or InProgress;
}
