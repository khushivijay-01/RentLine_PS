namespace RentLine.Models;

public sealed class GateCheckInRequest
{
    public int FlatId { get; init; }
    public string FlatNumber { get; init; } = "";
    public string Name { get; init; } = "";
    public string Kind { get; init; } = "";
    public string Direction { get; init; } = "IN";
}
