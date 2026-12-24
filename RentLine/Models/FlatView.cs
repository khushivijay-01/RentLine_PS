namespace RentLine.Models;

public sealed class FlatView
{
    public int Id { get; init; }
    public string Floor { get; init; } = "";
    public string Number { get; init; } = "";
    public decimal MonthlyRent { get; init; }
    public string Furnishing { get; init; } = "UNFURNISHED";
    public string Description { get; init; } = "";
    public string CreatedAt { get; init; } = "";
    public string ModifiedAt { get; init; } = "";
}
