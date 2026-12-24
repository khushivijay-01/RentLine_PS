namespace RentLine.Helpers;

public sealed class SmtpSettings
{
    public string Host { get; init; } = "";
    public int Port { get; init; } = 587;
    public string From { get; init; } = "";
    public string User { get; init; } = "";
    public string Password { get; init; } = "";

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Host) && !string.IsNullOrWhiteSpace(From);

    public static SmtpSettings? Load(string directory)
    {
        var fromEnvironment = FromEnvironment();
        if (fromEnvironment.IsConfigured)
        {
            return fromEnvironment;
        }

        foreach (var path in LocalFiles(directory))
        {
            if (!File.Exists(path))
            {
                continue;
            }

            var fromFile = FromFile(path);
            if (fromFile.IsConfigured)
            {
                return fromFile;
            }
        }

        return null;
    }

    private static SmtpSettings FromEnvironment()
    {
        var portText = Environment.GetEnvironmentVariable("RENTLINE_SMTP_PORT");
        return new SmtpSettings
        {
            Host = Environment.GetEnvironmentVariable("RENTLINE_SMTP_HOST") ?? "",
            Port = int.TryParse(portText, out var port) ? port : 587,
            From = Environment.GetEnvironmentVariable("RENTLINE_SMTP_FROM") ?? "",
            User = Environment.GetEnvironmentVariable("RENTLINE_SMTP_USER") ?? "",
            Password = Environment.GetEnvironmentVariable("RENTLINE_SMTP_PASSWORD") ?? ""
        };
    }

    private static IEnumerable<string> LocalFiles(string directory)
    {
        yield return Path.Combine(directory, "rentline-smtp.local");
        yield return Path.Combine(Directory.GetCurrentDirectory(), "rentline-smtp.local");
        yield return Path.Combine(AppContext.BaseDirectory, "rentline-smtp.local");
    }

    private static SmtpSettings FromFile(string path)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in File.ReadAllLines(path))
        {
            var trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith('#'))
            {
                continue;
            }

            var split = trimmed.Split('=', 2);
            if (split.Length == 2)
            {
                values[split[0].Trim()] = split[1].Trim();
            }
        }

        values.TryGetValue("HOST", out var host);
        values.TryGetValue("PORT", out var portText);
        values.TryGetValue("FROM", out var from);
        values.TryGetValue("USER", out var user);
        values.TryGetValue("PASSWORD", out var password);
        return new SmtpSettings
        {
            Host = string.IsNullOrWhiteSpace(host) ? "smtp.gmail.com" : host,
            Port = int.TryParse(portText, out var port) ? port : 587,
            From = from ?? "",
            User = user ?? "",
            Password = password ?? ""
        };
    }
}
