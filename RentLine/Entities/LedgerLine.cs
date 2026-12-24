namespace RentLine.Entities;

public sealed class LedgerLine
{
    public int Id { get; }
    public int StayId { get; }
    public string Type { get; }
    public decimal Amount { get; }
    public string? Period { get; }
    public string? Reason { get; }
    public int? ChargeLineId { get; }
    public int PostedByUserId { get; }
    public string PostedAt { get; }
    public string FlatNumber { get; }
    public string TenantName { get; }

    public LedgerLine(
        int id,
        int stayId,
        string type,
        decimal amount,
        string? period,
        string? reason,
        int? chargeLineId,
        int postedByUserId,
        string postedAt,
        string flatNumber = "",
        string tenantName = "")
    {
        Id = id;
        StayId = stayId;
        Type = type;
        Amount = amount;
        Period = period;
        Reason = reason;
        ChargeLineId = chargeLineId;
        PostedByUserId = postedByUserId;
        PostedAt = postedAt;
        FlatNumber = flatNumber;
        TenantName = tenantName;
    }
}
