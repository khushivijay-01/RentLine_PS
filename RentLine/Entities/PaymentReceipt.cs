namespace RentLine.Entities;

public sealed class PaymentReceipt
{
    public int Id { get; init; }
    public int StayId { get; init; }
    public decimal Amount { get; init; }
    public string IdempotencyKey { get; init; } = "";
    public string Method { get; init; } = "";
    public string Reference { get; init; } = "";
    public string PaidOn { get; init; } = "";
    public string ReceiptNumber { get; init; } = "";
    public string FlatNumber { get; init; } = "";
    public decimal RemainingBalance { get; init; }
}
