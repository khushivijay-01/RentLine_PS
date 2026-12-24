using RentLine.Entities;
using RentLine.Helpers;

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

    public IReadOnlyList<EmailLogEntry> GetAll()
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, RecipientRole, RecipientEmail, Subject, Result, SentAt, RelatedId
            FROM EmailLog
            ORDER BY Id DESC
            """;
        using var reader = command.ExecuteReader();
        var notices = new List<EmailLogEntry>();
        while (reader.Read())
        {
            notices.Add(new EmailLogEntry
            {
                Id = reader.GetInt32(0),
                RecipientRole = reader.GetString(1),
                RecipientEmail = reader.GetString(2),
                Subject = reader.GetString(3),
                Result = reader.GetString(4),
                SentAt = reader.GetString(5),
                RelatedId = reader.IsDBNull(6) ? null : reader.GetInt32(6)
            });
        }

        return notices;
    }

    public bool HasSentNotice(string recipientEmail, string subject)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COUNT(*)
            FROM EmailLog
            WHERE RecipientEmail = $email AND Subject = $subject AND Result = $result
            """;
        command.Parameters.AddWithValue("$email", recipientEmail);
        command.Parameters.AddWithValue("$subject", subject);
        command.Parameters.AddWithValue("$result", EmailSendStatus.Sent);
        return Convert.ToInt32(command.ExecuteScalar()) > 0;
    }
}
