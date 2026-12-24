namespace RentLine.Entities;

public sealed class OccupancyApplication
{
    public int RequestId { get; init; }
    public int FlatId { get; init; }
    public string FlatNumber { get; init; } = "";
    public string Floor { get; init; } = "";
    public int TenantUserId { get; init; }
    public string TenantFirstName { get; init; } = "";
    public string TenantLastName { get; init; } = "";
    public string TenantEmail { get; init; } = "";
    public string TenantPhone { get; init; } = "";
    public int RequestedByUserId { get; init; }
    public string RequestedByEmail { get; init; } = "";
    public string Status { get; init; } = "";
    public string CreatedAt { get; init; } = "";
    public string DateOfBirth { get; init; } = "";
    public string Address { get; init; } = "";
    public string EmergencyContactName { get; init; } = "";
    public string EmergencyContactPhone { get; init; } = "";
    public string OccupantsJson { get; init; } = "[]";
    public string Occupation { get; init; } = "";
    public string NeededUntil { get; init; } = "";
    public string RequestedMoveIn { get; init; } = "";
    public string IdentityStatus { get; init; } = "";
    public string? IdentityCheckedAt { get; init; }
    public string? IdentityCheckedBy { get; init; }
    public string? IdentityNote { get; init; }
    public string? DecisionNote { get; init; }
}
