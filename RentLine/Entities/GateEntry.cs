namespace RentLine.Entities;

public sealed class GateEntry
{
    public int Id { get; init; }
    public int BuildingId { get; init; }
    public int FlatId { get; init; }
    public string PersonName { get; init; } = "";
    public string Kind { get; init; } = "";
    public string Direction { get; init; } = "";
    public string EnteredAt { get; init; } = "";
    public int GuardUserId { get; init; }
    public string FlatNumber { get; init; } = "";
    public string GuardName { get; init; } = "";
}
