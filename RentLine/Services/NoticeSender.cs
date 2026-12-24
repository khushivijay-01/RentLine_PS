using RentLine.EmailTemplates;
using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Repositories;
using RentLine.Services.Interfaces;

namespace RentLine.Services;

public sealed class NoticeSender
{
    private readonly IEmailSender _emailSender;
    private readonly IEmailLogRepository _emailLog;
    private readonly IClock _clock;

    public NoticeSender(IEmailSender emailSender, IEmailLogRepository emailLog, IClock clock)
    {
        _emailSender = emailSender;
        _emailLog = emailLog;
        _clock = clock;
    }

    public bool SendComplaint(User recipient, Complaint complaint)
    {
        var subject = ComplaintNotice.Subject(complaint.FlatNumber, complaint.Category);
        var body = ComplaintNotice.Body(
            ComplaintNumber.FromId(complaint.Id),
            complaint.FlatNumber, complaint.TenantName, complaint.Category, complaint.Description, complaint.SubmittedAt);
        return Send(recipient, subject, body, complaint.Id, complaint.TenantEmail);
    }

    public bool SendPayment(User recipient, string flatNumber, decimal amount, string reference, decimal remainingBalance, int receiptId, string actorEmail)
    {
        var subject = PaymentNotice.Subject(flatNumber);
        var body = PaymentNotice.Body(flatNumber, amount, reference, remainingBalance);
        return Send(recipient, subject, body, receiptId, actorEmail);
    }

    public bool SendNotice(User recipient, string subject, string body, int relatedId, string actorEmail) =>
        Send(recipient, subject, body, relatedId, actorEmail);

    private bool Send(User recipient, string subject, string body, int relatedId, string actorEmail)
    {
        var sent = _emailSender.Send(recipient.Email, subject, body);
        _emailLog.Insert(
            RoleNames.NameOf(recipient.RoleId),
            recipient.Email,
            subject,
            body,
            relatedId,
            _clock.UtcNow.ToString("O"),
            EmailSendStatus.From(sent),
            actorEmail);
        return sent;
    }
}
