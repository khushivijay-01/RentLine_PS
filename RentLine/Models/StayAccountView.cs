namespace RentLine.Models;

public sealed class StayAccountView
{
    public int StayId { get; init; }
    public int FlatId { get; init; }
    public string FlatNumber { get; init; } = "";
    public string Floor { get; init; } = "";
    public string TenantName { get; init; } = "";
    public string TenantEmail { get; init; } = "";
    public bool IsCurrent { get; init; }
    public string MoveIn { get; init; } = "";
    public decimal MonthlyRent { get; init; }
    public decimal Balance { get; init; }
    public decimal LateFee { get; init; }
    public string? LastPaymentMethod { get; init; }
    public string? LastPaymentDate { get; init; }
    public int DueDay { get; init; }
    public int GraceDays { get; init; }
    public string FeeType { get; init; } = "";
    public decimal FeeAmount { get; init; }
    public IReadOnlyList<RentChargeView> RentCharges { get; init; } = [];
    public IReadOnlyList<LedgerLineView> Lines { get; init; } = [];
}
