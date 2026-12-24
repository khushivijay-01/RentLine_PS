namespace RentLine.EmailTemplates;

public static class ComplaintNotice
{
    public static string Subject(string flatNumber, string category) =>
        $"RentLine complaint for {flatNumber}: {category}";

    public static string Body(string complaintNumber, string flatNumber, string tenantName, string category, string description, string submittedAt)
    {
        return $"A complaint was submitted.{Environment.NewLine}{Environment.NewLine}" +
               $"Complaint: {complaintNumber}{Environment.NewLine}" +
               $"Flat: {flatNumber}{Environment.NewLine}" +
               $"Tenant: {tenantName}{Environment.NewLine}" +
               $"Category: {category}{Environment.NewLine}" +
               $"Description: {description}{Environment.NewLine}" +
               $"Time: {submittedAt}";
    }
}
