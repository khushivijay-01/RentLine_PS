using Microsoft.Data.Sqlite;
using RentLine.Entities;
using RentLine.Helpers;

namespace RentLine.Repositories;

public sealed class ComplaintRepository : IComplaintRepository
{
    private const string SelectSql = """
        SELECT c.Id, c.StayId, c.FlatId, c.Category, c.Description, c.Status, c.LinkedComplaintId, c.SubmittedAt,
            c.ModifiedAt, f.Number, u.FirstName, u.LastName, u.Email
        FROM Complaints c
        JOIN Flats f ON f.Id = c.FlatId
        JOIN Stays s ON s.Id = c.StayId
        JOIN Users u ON u.Id = s.TenantUserId
        """;

    private readonly SqliteConnectionFactory _connections;

    public ComplaintRepository(SqliteConnectionFactory connections)
    {
        _connections = connections;
    }

    public int Insert(Complaint complaint, string actor)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Complaints
                (StayId, FlatId, Category, Description, Status, LinkedComplaintId, SubmittedAt,
                 CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
            VALUES
                ($stayId, $flatId, $category, $description, $status, $linkedId, $submittedAt,
                 $submittedAt, $submittedAt, $actor, $actor);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("$stayId", complaint.StayId);
        command.Parameters.AddWithValue("$flatId", complaint.FlatId);
        command.Parameters.AddWithValue("$category", complaint.Category);
        command.Parameters.AddWithValue("$description", complaint.Description);
        command.Parameters.AddWithValue("$status", complaint.Status);
        command.Parameters.AddWithValue("$linkedId", complaint.LinkedComplaintId.HasValue ? complaint.LinkedComplaintId.Value : DBNull.Value);
        command.Parameters.AddWithValue("$submittedAt", complaint.SubmittedAt);
        command.Parameters.AddWithValue("$actor", actor);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public Complaint? GetById(int id) => Query(SelectSql + " WHERE c.Id = $id", "$id", id).FirstOrDefault();

    public IReadOnlyList<Complaint> GetAll() => Query(SelectSql + " ORDER BY c.SubmittedAt DESC, c.Id DESC");

    public IReadOnlyList<Complaint> GetForStay(int stayId) =>
        Query(SelectSql + " WHERE c.StayId = $stayId ORDER BY c.SubmittedAt DESC, c.Id DESC", "$stayId", stayId);

    public Complaint? GetLatestForStay(int stayId) =>
        Query(SelectSql + " WHERE c.StayId = $stayId ORDER BY c.SubmittedAt DESC, c.Id DESC LIMIT 1", "$stayId", stayId).FirstOrDefault();

    public Complaint? FindOpenDuplicate(int flatId, string category, string since)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = SelectSql + """
             WHERE c.FlatId = $flatId AND c.Category = $category AND c.Status IN ($open, $inProgress)
                AND c.SubmittedAt >= $since AND c.LinkedComplaintId IS NULL
             ORDER BY c.Id LIMIT 1
            """;
        command.Parameters.AddWithValue("$flatId", flatId);
        command.Parameters.AddWithValue("$category", category);
        command.Parameters.AddWithValue("$open", ComplaintCategories.Open);
        command.Parameters.AddWithValue("$inProgress", ComplaintCategories.InProgress);
        command.Parameters.AddWithValue("$since", since);
        using var reader = command.ExecuteReader();
        return reader.Read() ? Read(reader) : null;
    }

    public bool Update(int id, string category, string description, string status, string now, string actor)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Complaints SET Category = $category, Description = $description, Status = $status,
                ModifiedAt = $now, ModifiedBy = $actor
            WHERE Id = $id
            """;
        command.Parameters.AddWithValue("$category", category);
        command.Parameters.AddWithValue("$description", description);
        command.Parameters.AddWithValue("$status", status);
        command.Parameters.AddWithValue("$now", now);
        command.Parameters.AddWithValue("$actor", actor);
        command.Parameters.AddWithValue("$id", id);
        return command.ExecuteNonQuery() == 1;
    }

    public bool Delete(int id)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Complaints WHERE Id = $id";
        command.Parameters.AddWithValue("$id", id);
        return command.ExecuteNonQuery() == 1;
    }

    private IReadOnlyList<Complaint> Query(string sql, string? parameter = null, object? value = null)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        if (parameter != null) command.Parameters.AddWithValue(parameter, value);
        using var reader = command.ExecuteReader();
        var complaints = new List<Complaint>();
        while (reader.Read()) complaints.Add(Read(reader));
        return complaints;
    }

    private static Complaint Read(SqliteDataReader reader) => new()
    {
        Id = reader.GetInt32(0),
        StayId = reader.GetInt32(1),
        FlatId = reader.GetInt32(2),
        Category = reader.GetString(3),
        Description = reader.GetString(4),
        Status = reader.GetString(5),
        LinkedComplaintId = reader.IsDBNull(6) ? null : reader.GetInt32(6),
        SubmittedAt = reader.GetString(7),
        ModifiedAt = reader.GetString(8),
        FlatNumber = reader.GetString(9),
        TenantName = $"{reader.GetString(10)} {reader.GetString(11)}".Trim(),
        TenantEmail = reader.GetString(12)
    };
}
