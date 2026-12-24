namespace RentLine.EmailTemplates;

public static class VerificationNotice
{
    public const string Subject = "Verify your RentLine account";

    public static string Body(string firstName, string token)
    {
        return $"Hello {firstName},{Environment.NewLine}{Environment.NewLine}" +
               $"Your RentLine verification code is {token}.{Environment.NewLine}" +
               "Enter this code to verify your email, then log in.";
    }
}
