using RentLine.Helpers;
using RentLine.Models;
using RentLine.Repositories;
using RentLine.Services.Interfaces;

namespace RentLine.Services;

public sealed class EmailLogService : IEmailLogService
{
    private readonly IEmailLogRepository _emailLog;
    private readonly IAuthService _auth;
    private readonly BuildingOwnerRule _ownerRule;

    public EmailLogService(IEmailLogRepository emailLog, IAuthService auth, BuildingOwnerRule ownerRule)
    {
        _emailLog = emailLog;
        _auth = auth;
        _ownerRule = ownerRule;
    }

    public EmailLogQueryResult Get()
    {
        var refused = _ownerRule.Check(_auth.GetCurrentUser());
        if (refused != null) return EmailLogQueryResult.Fail(refused);
        return EmailLogQueryResult.Success(_emailLog.GetAll().Select(item => new EmailLogView
        {
            Id = item.Id,
            RecipientRole = item.RecipientRole,
            RecipientEmail = item.RecipientEmail,
            Subject = item.Subject,
            Result = item.Result,
            SentAt = item.SentAt,
            RelatedId = item.RelatedId
        }).ToList());
    }
}
