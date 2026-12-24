namespace RentLine.EmailTemplates;

public static class MoveOutNotice
{
    public static string Subject(string flatNumber, string action) =>
        $"RentLine move-out {action} for {flatNumber}";

    public static string Body(string flatNumber, string tenantName, string action, string detail)
    {
        return $"A move-out {action} was recorded.{Environment.NewLine}{Environment.NewLine}" +
               $"Flat: {flatNumber}{Environment.NewLine}" +
               $"Tenant: {tenantName}{Environment.NewLine}" +
               $"Detail: {detail}";
    }
}
