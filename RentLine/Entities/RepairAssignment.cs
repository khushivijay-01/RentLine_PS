namespace RentLine.Entities;

public sealed class RepairAssignment
{
    public int Id { get; init; }
    public int RepairId { get; init; }
    public string WorkerName { get; init; } = "";
    public string Phone { get; init; } = "";
    public string FlatNumber { get; init; } = "";
    public string ScheduledAt { get; init; } = "";
}
