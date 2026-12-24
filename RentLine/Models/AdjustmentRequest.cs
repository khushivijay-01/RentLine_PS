namespace RentLine.Models;

public sealed class AdjustmentRequest
{
    public int FlatId { get; init; }
    public decimal Amount { get; init; }
    public string Reason { get; init; } = "";
}
