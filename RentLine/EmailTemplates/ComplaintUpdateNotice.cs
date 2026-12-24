namespace RentLine.EmailTemplates;

public static class ComplaintUpdateNotice
{
    public static string Subject(string flatNumber, string action) =>
        $"RentLine complaint {action} for {flatNumber}";

    public static string Body(string complaintNumber, string flatNumber, string tenantName, string category, string description, string action)
    {
        return $"A complaint was {action}.{Environment.NewLine}{Environment.NewLine}" +
               $"Complaint: {complaintNumber}{Environment.NewLine}" +
               $"Flat: {flatNumber}{Environment.NewLine}" +
               $"Tenant: {tenantName}{Environment.NewLine}" +
               $"Category: {category}{Environment.NewLine}" +
               $"Description: {description}";
    }
}
