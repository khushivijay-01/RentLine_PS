namespace RentLine.Models;

public sealed class ResetCodeRequest
{
    public string Email { get; init; } = "";
    public string Code { get; init; } = "";
}
