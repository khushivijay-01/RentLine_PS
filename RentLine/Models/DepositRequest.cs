namespace RentLine.Models;

public sealed class DepositRequest
{
    public int FlatId { get; init; }
    public decimal Amount { get; init; }
    public string Date { get; init; } = "";
}
