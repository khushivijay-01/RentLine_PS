namespace RentLine.Models;

public sealed class ChangeRoleRequest
{
    public string Email { get; init; } = "";
    public string Role { get; init; } = "";
}
