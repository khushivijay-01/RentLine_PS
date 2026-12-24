namespace RentLine.EmailTemplates;

public static class PaymentNotice
{
    public static string Subject(string flatNumber) => $"RentLine payment received for {flatNumber}";

    public static string Body(string flatNumber, decimal amount, string reference, decimal remainingBalance)
    {
        return $"A payment was recorded.{Environment.NewLine}{Environment.NewLine}" +
               $"Flat: {flatNumber}{Environment.NewLine}" +
               $"Amount received: {amount}{Environment.NewLine}" +
               $"Receipt reference: {reference}{Environment.NewLine}" +
               $"Remaining balance: {remainingBalance}";
    }
}
