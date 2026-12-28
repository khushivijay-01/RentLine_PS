namespace RentLine.Entities;

public sealed class User
{
    public int Id { get; init; }
    public string FirstName { get; init; } = "";
    public string LastName { get; init; } = "";
    public string Email { get; init; } = "";
    public string Phone { get; init; } = "";
    public string PasswordHash { get; init; } = "";
    public int RoleId { get; init; }
    public bool Verified { get; init; }
    public string? VerificationToken { get; init; }
    public string? VerificationExpiry { get; init; }
    public string? RefreshToken { get; init; }
    public string? RefreshTokenExpiry { get; init; }
    public string? ResetToken { get; init; }
    public string? ResetExpiry { get; init; }
    public string CreatedBy { get; init; } = "";
    public string ModifiedBy { get; init; } = "";
}
