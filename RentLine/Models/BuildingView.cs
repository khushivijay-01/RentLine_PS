namespace RentLine.Models;

public sealed class BuildingView
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public string TimeZone { get; init; } = "";
    public int DueDay { get; init; }
    public int GraceDays { get; init; }
    public string FeeType { get; init; } = "";
    public decimal FeeAmount { get; init; }
    public string CreatedAt { get; init; } = "";
    public string ModifiedAt { get; init; } = "";
}
