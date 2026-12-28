namespace RentLine.Models;

public sealed class FlatRequest
{
    public string Floor { get; init; } = "";
    public string Number { get; init; } = "";
    public decimal MonthlyRent { get; init; }
}
