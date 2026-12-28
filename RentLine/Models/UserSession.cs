namespace RentLine.Models;

public sealed class UserSession
{
    public int UserId { get; init; }
    public string Email { get; init; } = "";
    public string Role { get; init; } = "";
}
