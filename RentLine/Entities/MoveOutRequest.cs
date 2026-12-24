namespace RentLine.Entities;

public sealed class MoveOutRequest
{
    public int RequestId { get; init; }
    public int FlatId { get; init; }
    public int TenantUserId { get; init; }
    public string FlatNumber { get; init; } = "";
    public string Floor { get; init; } = "";
    public string TenantName { get; init; } = "";
    public string TenantEmail { get; init; } = "";
    public string RequestedByEmail { get; init; } = "";
    public string Status { get; init; } = "";
    public string? MoveDate { get; init; }
    public string? DamageAmount { get; init; }
    public string? DecisionNote { get; init; }
    public string CreatedAt { get; init; } = "";
}
