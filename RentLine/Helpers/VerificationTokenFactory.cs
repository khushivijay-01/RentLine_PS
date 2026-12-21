using System.Security.Cryptography;

namespace RentLine.Helpers;

public sealed class VerificationTokenFactory
{
    public string Create()
    {
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
    }
}
