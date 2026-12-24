namespace RentLine.Entities;

public sealed class Complaint
{
    public int Id { get; init; }
    public int StayId { get; init; }
    public int FlatId { get; init; }
    public string Category { get; init; } = "";
    public string Description { get; init; } = "";
    public string Status { get; init; } = "";
    public int? LinkedComplaintId { get; init; }
    public string SubmittedAt { get; init; } = "";
    public string ModifiedAt { get; init; } = "";
    public string FlatNumber { get; init; } = "";
    public string TenantName { get; init; } = "";
    public string TenantEmail { get; init; } = "";
}
