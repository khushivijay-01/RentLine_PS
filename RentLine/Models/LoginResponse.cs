namespace RentLine.Models;

public sealed class LoginResponse
{
    public string Token { get; init; } = "";
    public string RefreshToken { get; init; } = "";
    public string RefreshTokenExpiry { get; init; } = "";
    public int UserId { get; init; }
    public string Email { get; init; } = "";
    public string Role { get; init; } = "";
}
