using RentLine.EmailTemplates;
using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Repositories;
using RentLine.Services.Interfaces;

namespace RentLine.Services;

public sealed class AuthNoticeSender
{
    private readonly IEmailSender _emailSender;
    private readonly IEmailLogRepository _emailLog;
    private readonly IClock _clock;

    public AuthNoticeSender(IEmailSender emailSender, IEmailLogRepository emailLog, IClock clock)
    {
        _emailSender = emailSender;
        _emailLog = emailLog;
        _clock = clock;
    }

    public bool SendVerification(int userId, string role, string email, string firstName, string token)
    {
        var body = VerificationNotice.Body(firstName, token);
        var sent = _emailSender.Send(email, VerificationNotice.Subject, body);
        Log(role, email, VerificationNotice.Subject, "Verification email. The code is not stored.", userId, sent, email);
        return sent;
    }

    public void SendReset(User user, string code)
    {
        var body = PasswordResetNotice.Body(user.FirstName, code);
        var sent = _emailSender.Send(user.Email, PasswordResetNotice.Subject, body);
        Log(RoleNames.NameOf(user.RoleId), user.Email, PasswordResetNotice.Subject, "Password reset email. The code is not stored.", user.Id, sent, user.Email);
    }

    public bool SendAccount(User user, string action, string detail)
    {
        var subject = AccountNotice.Subject(action);
        var body = AccountNotice.Body($"{user.FirstName} {user.LastName}".Trim(), action, detail);
        var sent = _emailSender.Send(user.Email, subject, body);
        Log(RoleNames.NameOf(user.RoleId), user.Email, subject, body, user.Id, sent, user.Email);
        return sent;
    }

    private void Log(string role, string email, string subject, string body, int userId, bool sent, string actor)
    {
        _emailLog.Insert(role, email, subject, body, userId, _clock.UtcNow.ToString("O"), EmailSendStatus.From(sent), actor);
    }
}
