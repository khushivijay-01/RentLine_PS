namespace RentLine.Repositories;

public sealed class AuditLogRepository : IAuditLogRepository
{
    private readonly SqliteConnectionFactory _connections;

    public AuditLogRepository(SqliteConnectionFactory connections)
    {
        _connections = connections;
    }

    public void Insert(int userId, string action, int? recordId, string at, string actorEmail)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO AuditLogs (UserId, Action, RecordId, At, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
            VALUES ($userId, $action, $recordId, $at, $at, $at, $actorEmail, $actorEmail)
            """;
        command.Parameters.AddWithValue("$userId", userId);
        command.Parameters.AddWithValue("$action", action);
        command.Parameters.AddWithValue("$recordId", recordId.HasValue ? recordId.Value : DBNull.Value);
        command.Parameters.AddWithValue("$at", at);
        command.Parameters.AddWithValue("$actorEmail", actorEmail);
        command.ExecuteNonQuery();
    }
}
