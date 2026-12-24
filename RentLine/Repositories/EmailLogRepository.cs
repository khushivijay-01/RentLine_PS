namespace RentLine.Repositories;

public sealed class EmailLogRepository : IEmailLogRepository
{
    private readonly SqliteConnectionFactory _connections;

    public EmailLogRepository(SqliteConnectionFactory connections)
    {
        _connections = connections;
    }

    public void Insert(string recipientRole, string recipientEmail, string subject, string body, int? relatedId, string sentAt, string result, string actorEmail)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO EmailLog (
                RecipientRole, RecipientEmail, Subject, Body, RelatedId, SentAt, Result,
                CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
            VALUES (
                $role, $email, $subject, $body, $relatedId, $sentAt, $result,
                $sentAt, $sentAt, $actorEmail, $actorEmail)
            """;
        command.Parameters.AddWithValue("$role", recipientRole);
        command.Parameters.AddWithValue("$email", recipientEmail);
        command.Parameters.AddWithValue("$subject", subject);
        command.Parameters.AddWithValue("$body", body);
        command.Parameters.AddWithValue("$relatedId", relatedId.HasValue ? relatedId.Value : DBNull.Value);
        command.Parameters.AddWithValue("$sentAt", sentAt);
        command.Parameters.AddWithValue("$result", result);
        command.Parameters.AddWithValue("$actorEmail", actorEmail);
        command.ExecuteNonQuery();
    }
}
