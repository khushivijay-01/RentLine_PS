namespace RentLine.Models;

public sealed class InviteRequest
{
    public string FirstName { get; init; } = "";
    public string LastName { get; init; } = "";
    public string Email { get; init; } = "";
    public string Phone { get; init; } = "";
    public string Role { get; init; } = "";
}
