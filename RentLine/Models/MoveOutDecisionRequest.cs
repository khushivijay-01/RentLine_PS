namespace RentLine.Models;

public sealed class MoveOutDecisionRequest
{
    public string MoveOutDate { get; init; } = "";
    public decimal DamageAmount { get; init; }
    public string Note { get; init; } = "";
    public string Reason { get; init; } = "";
}
