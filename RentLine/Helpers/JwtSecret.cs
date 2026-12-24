namespace RentLine.Helpers;

public static class JwtSecret
{
    public const string Issuer = "RentLine";
    public const string Audience = "RentLine-User";

    public static string Load(string directory)
    {
        var fromEnvironment = Environment.GetEnvironmentVariable("RENTLINE_JWT_SECRET");
        if (!string.IsNullOrWhiteSpace(fromEnvironment))
        {
            return fromEnvironment;
        }

        var path = Path.Combine(directory, "rentline-jwt.local");
        if (File.Exists(path))
        {
            return File.ReadAllText(path).Trim();
        }

        var created = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48));
        File.WriteAllText(path, created);
        return created;
    }
}
