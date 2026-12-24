namespace RentLine.Services.Interfaces;

public interface IEmailSender
{
    bool Send(string recipientEmail, string subject, string body);
}
