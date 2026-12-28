namespace RentLine.Models;

public sealed class AvailableFlatView
{
    public int Id { get; init; }
    public string Floor { get; init; } = "";
    public string Number { get; init; } = "";
    public decimal MonthlyRent { get; init; }
}
