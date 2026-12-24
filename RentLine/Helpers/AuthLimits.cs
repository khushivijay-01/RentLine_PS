namespace RentLine.Helpers;

public static class AuthLimits
{
    public const int MinimumPasswordLength = 12;
    public const int MaximumPasswordLength = 64;
    public const int PhoneDigitCount = 10;
    public const string PasswordSymbols = "@$!#%*?&";
    public const int VerificationHours = 24;
    public const int ResetCodeMinutes = 15;
    public const int AccessTokenHours = 24;
    public const int RefreshTokenDays = 7;
    public const int InviteDays = 7;
    public const int PasswordIterations = 100_000;
    public const string PasswordRuleMessage =
        "Password must be at least 12 characters and include an uppercase letter, a lowercase letter, a number, and one of @$!#%*?&.";
}
