namespace RentLine.Models;

public sealed class VerifyRequest
{
    public string Email { get; init; } = "";
    public string Token { get; init; } = "";
}
