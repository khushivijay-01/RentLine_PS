namespace RentLine.EmailTemplates;

public static class GateNotice
{
    public static string Subject(string flatNumber, string action) =>
        $"RentLine gate {action} for {flatNumber}";

    public static string Body(string flatNumber, string personName, string action, string detail)
    {
        return $"A gate {action} was recorded.{Environment.NewLine}{Environment.NewLine}" +
               $"Flat: {flatNumber}{Environment.NewLine}" +
               $"Person: {personName}{Environment.NewLine}" +
               $"Detail: {detail}";
    }
}
