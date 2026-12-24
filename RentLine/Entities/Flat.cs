using RentLine.Helpers;

namespace RentLine.Entities;

public sealed class Flat
{
    public int Id { get; init; }
    public int BuildingId { get; init; }
    public string Floor { get; init; } = "";
    public string Number { get; init; } = "";
    public decimal MonthlyRent { get; init; }
    public string Furnishing { get; init; } = BuildingLimits.FlatUnfurnished;
    public string Description { get; init; } = "";
    public string CreatedAt { get; init; } = "";
    public string ModifiedAt { get; init; } = "";
}
