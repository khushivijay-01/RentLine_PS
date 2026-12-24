namespace RentLine.Models;

public sealed class ComplaintView
{
    public int Id { get; init; }
    public string ComplaintNumber { get; init; } = "";
    public int FlatId { get; init; }
    public string FlatNumber { get; init; } = "";
    public string TenantName { get; init; } = "";
    public string Category { get; init; } = "";
    public string Description { get; init; } = "";
    public string Status { get; init; } = "";
    public string RepairStatus { get; init; } = "";
    public int? LinkedComplaintId { get; init; }
    public string SubmittedAt { get; init; } = "";
    public string ModifiedAt { get; init; } = "";
}
