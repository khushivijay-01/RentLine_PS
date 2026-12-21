namespace RentLine.Helpers;

public static class PhoneNumber
{
    public static bool HasTenDigits(string phone)
    {
        return phone.Count(char.IsDigit) == AuthLimits.PhoneDigitCount
            && phone.All(char.IsDigit);
    }
}
