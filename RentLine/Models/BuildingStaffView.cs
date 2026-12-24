namespace RentLine.Models;

public sealed class BuildingStaffView
{
    public int UserId { get; init; }
    public string FirstName { get; init; } = "";
    public string LastName { get; init; } = "";
    public string Email { get; init; } = "";
    public string Phone { get; init; } = "";
    public string RoleName { get; init; } = "";
}
