namespace RentLine.EmailTemplates;

public static class MoneyNotice
{
    public static string Subject(string flatNumber, string action) =>
        $"RentLine {action} for {flatNumber}";

    public static string Body(string flatNumber, string tenantName, string action, decimal amount, string detail)
    {
        return $"A {action} was recorded.{Environment.NewLine}{Environment.NewLine}" +
               $"Flat: {flatNumber}{Environment.NewLine}" +
               $"Tenant: {tenantName}{Environment.NewLine}" +
               $"Amount: {amount}{Environment.NewLine}" +
               $"Detail: {detail}";
    }
}
