namespace RentLine.Entities;

public sealed class BuildingStaff
{
    public int BuildingId { get; init; }
    public int UserId { get; init; }
    public int RoleId { get; init; }
    public string CreatedAt { get; init; } = "";
    public string ModifiedAt { get; init; } = "";
    public string CreatedBy { get; init; } = "";
    public string ModifiedBy { get; init; } = "";
}
