namespace RentLine.EmailTemplates;

public static class RepairNotice
{
    public static string Subject(string flatNumber, string action) =>
        $"RentLine repair {action} for {flatNumber}";

    public static string Body(string flatNumber, string tenantName, string action, string status, string workerName)
    {
        return $"A repair {action} was recorded.{Environment.NewLine}{Environment.NewLine}" +
               $"Flat: {flatNumber}{Environment.NewLine}" +
               $"Tenant: {tenantName}{Environment.NewLine}" +
               $"Status: {status}{Environment.NewLine}" +
               $"Worker: {workerName}";
    }
}
