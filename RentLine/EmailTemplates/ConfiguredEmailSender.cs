using RentLine.Helpers;
using RentLine.Services.Interfaces;

namespace RentLine.EmailTemplates;

public sealed class ConfiguredEmailSender : IEmailSender
{
    private readonly IEmailSender _smtpSender;
    private readonly IEmailSender _fileSender;
    private readonly SmtpSettings? _settings;

    public ConfiguredEmailSender(IEmailSender smtpSender, IEmailSender fileSender, SmtpSettings? settings)
    {
        _smtpSender = smtpSender;
        _fileSender = fileSender;
        _settings = settings;
    }

    public bool Send(string recipientEmail, string subject, string body)
    {
        if (_settings != null && _settings.IsConfigured)
        {
            return _smtpSender.Send(recipientEmail, subject, body);
        }

        return _fileSender.Send(recipientEmail, subject, body);
    }
}
