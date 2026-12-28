namespace RentLine.EmailTemplates;

public static class BuildingNotice
{
    public static string Subject(string action) => $"RentLine building {action}";

    public static string Body(string action, string detail)
    {
        return $"A building {action} was recorded.{Environment.NewLine}{Environment.NewLine}" +
               $"Detail: {detail}";
    }
}
