namespace RentLine.Models;

public sealed class UserView
{
    public int Id { get; init; }
    public string FirstName { get; init; } = "";
    public string LastName { get; init; } = "";
    public string Email { get; init; } = "";
    public string Phone { get; init; } = "";
    public int RoleId { get; init; }
    public string RoleName { get; init; } = "";
    public bool Verified { get; init; }
}
