namespace RentLine.Models;

public sealed class UpdateProfileRequest
{
    public string FirstName { get; init; } = "";
    public string LastName { get; init; } = "";
    public string Phone { get; init; } = "";
}
