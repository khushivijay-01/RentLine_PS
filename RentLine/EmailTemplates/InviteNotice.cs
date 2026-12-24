namespace RentLine.EmailTemplates;

public static class InviteNotice
{
    public const string Subject = "You are invited to RentLine";

    public static string Body(string firstName, string invitedBy, string code)
    {
        return $"Hello {firstName},{Environment.NewLine}{Environment.NewLine}" +
               $"{invitedBy} invited you to join RentLine.{Environment.NewLine}" +
               $"Your invitation code is {code}.{Environment.NewLine}" +
               "Open the invitation page, enter this code, then create your password.";
    }
}
