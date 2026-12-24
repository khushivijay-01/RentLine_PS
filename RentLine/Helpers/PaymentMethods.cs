namespace RentLine.Helpers;

public static class PaymentMethods
{
    public const string Cash = "CASH";
    public const string Upi = "UPI";
    public const string DebitCard = "DEBIT_CARD";
    public const string CreditCard = "CREDIT_CARD";
    public const string Other = "OTHER";

    public static bool IsAllowed(string method) =>
        method is Cash or Upi or DebitCard or CreditCard or Other;
}
