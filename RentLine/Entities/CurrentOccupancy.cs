namespace RentLine.Entities;

public sealed class CurrentOccupancy
{
    public string FlatNumber { get; init; } = "";
    public string Floor { get; init; } = "";
    public string TenantFirstName { get; init; } = "";
    public string TenantLastName { get; init; } = "";
}
