using System.Text.Json.Serialization;

namespace RentLine.Models;

public sealed class BuildingOverviewView
{
    public string Name { get; init; } = "";
    public string TimeZone { get; init; } = "";
    public int DueDay { get; init; }
    public int GraceDays { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? FeeType { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public decimal? FeeAmount { get; init; }
    public int FloorCount { get; init; }
    public int FlatCount { get; init; }
    public IReadOnlyList<BuildingContactView> Contacts { get; init; } = [];
}
