namespace RentLine.Models;

public sealed class OccupancyDecisionRequest
{
    public string MoveInDate { get; init; } = "";
    public string Reason { get; init; } = "";
}
