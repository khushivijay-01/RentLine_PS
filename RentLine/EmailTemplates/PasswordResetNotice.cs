namespace RentLine.EmailTemplates;

public static class PasswordResetNotice
{
    public const string Subject = "Reset your RentLine password";

    public static string Body(string firstName, string code)
    {
        return $"Hello {firstName},{Environment.NewLine}{Environment.NewLine}" +
               $"Your RentLine password reset code is {code}.{Environment.NewLine}" +
               "This code expires in 15 minutes.";
    }
}
