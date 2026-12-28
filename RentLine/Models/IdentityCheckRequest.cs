namespace RentLine.Models;

public sealed class IdentityCheckRequest
{
    public bool Verified { get; init; }
    public string Note { get; init; } = "";
}
