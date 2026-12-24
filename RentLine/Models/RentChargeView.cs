namespace RentLine.Models;

public sealed class RentChargeView
{
    public int ChargeLineId { get; init; }
    public string Period { get; init; } = "";
    public decimal ChargedAmount { get; init; }
    public decimal AmountRemaining { get; init; }
    public string DueDate { get; init; } = "";
    public string GraceEndsOn { get; init; } = "";
    public string Status { get; init; } = "";
}
