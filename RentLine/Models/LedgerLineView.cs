namespace RentLine.Models;

public sealed class LedgerLineView
{
    public int Id { get; init; }
    public int StayId { get; init; }
    public string FlatNumber { get; init; } = "";
    public string TenantName { get; init; } = "";
    public string Type { get; init; } = "";
    public decimal Amount { get; init; }
    public string? Period { get; init; }
    public string? Reason { get; init; }
    public string PostedAt { get; init; } = "";
}
