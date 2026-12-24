namespace RentLine.Repositories;

public interface IEmailLogRepository
{
    void Insert(string recipientRole, string recipientEmail, string subject, string body, int? relatedId, string sentAt, string result, string actorEmail);
    IReadOnlyList<Entities.EmailLogEntry> GetAll();
    bool HasSentNotice(string recipientEmail, string subject);
}
