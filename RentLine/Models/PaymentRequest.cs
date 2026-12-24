namespace RentLine.Models;

public sealed class PaymentRequest
{
    public int FlatId { get; init; }
    public decimal Amount { get; init; }
    public string Date { get; init; } = "";
    public string Method { get; init; } = "";
    public string Reference { get; init; } = "";
    public string Reason { get; init; } = "";
    public string Key { get; init; } = "";
}
