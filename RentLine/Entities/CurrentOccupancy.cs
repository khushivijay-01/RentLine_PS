namespace RentLine.Entities;

public sealed class CurrentOccupancy
{
    public int StayId { get; init; }
    public string FlatNumber { get; init; } = "";
    public string Floor { get; init; } = "";
    public string TenantFirstName { get; init; } = "";
    public string TenantLastName { get; init; } = "";
    public string TenantEmail { get; init; } = "";
    public string TenantPhone { get; init; } = "";
    public string MoveIn { get; init; } = "";
}
