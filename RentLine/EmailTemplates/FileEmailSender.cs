using RentLine.Services.Interfaces;

namespace RentLine.EmailTemplates;

public sealed class FileEmailSender : IEmailSender
{
    private readonly string _outboxPath;

    public FileEmailSender(string outboxPath)
    {
        _outboxPath = outboxPath;
    }

    public bool Send(string recipientEmail, string subject, string body)
    {
        var message =
            $"To: {recipientEmail}{Environment.NewLine}" +
            $"Subject: {subject}{Environment.NewLine}" +
            $"{body}{Environment.NewLine}{Environment.NewLine}";
        File.AppendAllText(_outboxPath, message);
        return true;
    }
}
