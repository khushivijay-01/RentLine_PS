namespace RentLine.Models;

public sealed class InviteAcceptRequest
{
    public string Email { get; init; } = "";
    public string Code { get; init; } = "";
}
