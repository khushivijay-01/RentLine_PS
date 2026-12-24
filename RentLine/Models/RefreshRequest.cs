namespace RentLine.Models;

public sealed class RefreshRequest
{
    public string Email { get; init; } = "";
    public string RefreshToken { get; init; } = "";
}
