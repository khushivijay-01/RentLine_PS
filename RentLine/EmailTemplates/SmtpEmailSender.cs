using System.Net;
using System.Net.Mail;
using RentLine.Helpers;
using RentLine.Services.Interfaces;

namespace RentLine.EmailTemplates;

public sealed class SmtpEmailSender : IEmailSender
{
    private readonly SmtpSettings? _settings;

    public SmtpEmailSender(SmtpSettings? settings)
    {
        _settings = settings;
    }

    public bool Send(string recipientEmail, string subject, string body)
    {
        if (_settings == null || !_settings.IsConfigured)
        {
            return false;
        }

        try
        {
            using var client = new SmtpClient(_settings.Host, _settings.Port)
            {
                EnableSsl = true,
                Credentials = string.IsNullOrWhiteSpace(_settings.User)
                    ? CredentialCache.DefaultNetworkCredentials
                    : new NetworkCredential(_settings.User, _settings.Password)
            };
            using var message = new MailMessage(_settings.From, recipientEmail, subject, body);
            client.Send(message);
            return true;
        }
        catch (SmtpException)
        {
            return false;
        }
    }
}
