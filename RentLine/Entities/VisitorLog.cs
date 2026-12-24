namespace RentLine.Entities;

public sealed class VisitorLog
{
    public int Id { get; init; }
    public int BuildingId { get; init; }
    public string PersonName { get; init; } = "";
    public string Phone { get; init; } = "";
    public string CheckedInAt { get; init; } = "";
    public string CheckedOutAt { get; init; } = "";
    public int GuardUserId { get; init; }
    public string GuardName { get; init; } = "";
}
