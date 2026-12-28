namespace RentLine.EmailTemplates;

public static class AccountNotice
{
    public static string Subject(string action) => $"RentLine account {action}";

    public static string Body(string personName, string action, string detail)
    {
        return $"An account {action} was recorded.{Environment.NewLine}{Environment.NewLine}" +
               $"Person: {personName}{Environment.NewLine}" +
               $"Detail: {detail}";
    }
}
