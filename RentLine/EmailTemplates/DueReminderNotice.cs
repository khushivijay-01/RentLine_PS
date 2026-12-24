namespace RentLine.EmailTemplates;

public static class DueReminderNotice
{
    public static string Subject(string flatNumber, string dueDate) =>
        $"RentLine rent due for {flatNumber} on {dueDate}";

    public static string Body(string flatNumber, string tenantName, string period, string dueDate, decimal amountRemaining)
    {
        return $"Rent is due and still unpaid.{Environment.NewLine}{Environment.NewLine}" +
               $"Flat: {flatNumber}{Environment.NewLine}" +
               $"Tenant: {tenantName}{Environment.NewLine}" +
               $"Period: {period}{Environment.NewLine}" +
               $"Due date: {dueDate}{Environment.NewLine}" +
               $"Amount remaining: {amountRemaining}";
    }
}
