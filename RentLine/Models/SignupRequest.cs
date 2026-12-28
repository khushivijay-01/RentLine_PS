namespace RentLine.Models;

public sealed class SignupRequest
{
    public string FirstName { get; init; } = "";
    public string LastName { get; init; } = "";
    public string Email { get; init; } = "";
    public string Phone { get; init; } = "";
    public string Password { get; init; } = "";
}
