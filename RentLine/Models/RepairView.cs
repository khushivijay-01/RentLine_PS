namespace RentLine.Models;

public sealed class RepairView
{
    public int Id { get; init; }
    public int FlatId { get; init; }
    public string ComplaintNumber { get; init; } = "";
    public string FlatNumber { get; init; } = "";
    public string TenantName { get; init; } = "";
    public string Category { get; init; } = "";
    public string Status { get; init; } = "";
    public string? WorkerName { get; init; }
    public string? WorkerPhone { get; init; }
    public string? ScheduledAt { get; init; }
}
