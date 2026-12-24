namespace RentLine.Models;

public sealed class RepairAssignRequest
{
    public string WorkerName { get; init; } = "";
    public string Phone { get; init; } = "";
    public string ScheduledAt { get; init; } = "";
}
