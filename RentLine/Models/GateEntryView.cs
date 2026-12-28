namespace RentLine.Models;

public sealed class GateEntryView
{
    public int Id { get; init; }
    public string FlatNumber { get; init; } = "";
    public string PersonName { get; init; } = "";
    public string Kind { get; init; } = "";
    public string Direction { get; init; } = "";
    public string EnteredAt { get; init; } = "";
    public string GuardName { get; init; } = "";
}
