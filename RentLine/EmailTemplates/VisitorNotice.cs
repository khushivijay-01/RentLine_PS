namespace RentLine.EmailTemplates;

public static class VisitorNotice
{
    public static string Subject(string action) => $"RentLine visitor {action}";

    public static string Body(string personName, string phone, string action, string checkedInAt, string checkedOutAt)
    {
        return $"A visitor {action} was recorded.{Environment.NewLine}{Environment.NewLine}" +
               $"Person: {personName}{Environment.NewLine}" +
               $"Phone: {phone}{Environment.NewLine}" +
               $"Check-in: {checkedInAt}{Environment.NewLine}" +
               $"Check-out: {(string.IsNullOrWhiteSpace(checkedOutAt) ? "Still inside" : checkedOutAt)}";
    }
}
