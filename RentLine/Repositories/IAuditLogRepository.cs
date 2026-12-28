namespace RentLine.Repositories;

public interface IAuditLogRepository
{
    void Insert(int userId, string action, int? recordId, string at, string actorEmail);
}
