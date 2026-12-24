namespace RentLine.Models;

public sealed class CurrentOccupancyView
{
    public string FlatNumber { get; init; } = "";
    public string Floor { get; init; } = "";
    public string TenantName { get; init; } = "";
}
