namespace RentLine.Models;

public sealed class BuildingRequest
{
    public string Name { get; init; } = "";
    public string TimeZone { get; init; } = "UTC";
    public int DueDay { get; init; }
    public int GraceDays { get; init; }
    public string FeeType { get; init; } = "";
    public decimal FeeAmount { get; init; }
}
