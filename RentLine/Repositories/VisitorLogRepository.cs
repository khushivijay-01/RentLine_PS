using Microsoft.Data.Sqlite;
using RentLine.Entities;

namespace RentLine.Repositories;

public sealed class VisitorLogRepository : IVisitorLogRepository
{
    private readonly SqliteConnectionFactory _connections;

    public VisitorLogRepository(SqliteConnectionFactory connections)
    {
        _connections = connections;
    }

    public int Insert(VisitorLog log, string now, string actor)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO VisitorLogs
                (BuildingId, PersonName, Phone, CheckedInAt, CheckedOutAt, GuardUserId,
                 CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
            VALUES ($buildingId, $person, $phone, $checkedInAt, $checkedOutAt, $guardUserId,
                    $now, $now, $actor, $actor);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("$buildingId", log.BuildingId);
        command.Parameters.AddWithValue("$person", log.PersonName);
        command.Parameters.AddWithValue("$phone", log.Phone);
        command.Parameters.AddWithValue("$checkedInAt", log.CheckedInAt);
        command.Parameters.AddWithValue("$checkedOutAt", string.IsNullOrWhiteSpace(log.CheckedOutAt) ? DBNull.Value : log.CheckedOutAt);
        command.Parameters.AddWithValue("$guardUserId", log.GuardUserId);
        command.Parameters.AddWithValue("$now", now);
        command.Parameters.AddWithValue("$actor", actor);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public VisitorLog? GetById(int id) => Query(" WHERE v.Id = $id", new Dictionary<string, object> { ["$id"] = id }).FirstOrDefault();

    public IReadOnlyList<VisitorLog> GetAll() => Query(" ORDER BY v.CheckedInAt DESC, v.Id DESC");

    public IReadOnlyList<VisitorLog> GetCheckedInBetween(string fromInclusive, string toExclusive) =>
        Query(
            " WHERE v.CheckedInAt >= $fromInclusive AND v.CheckedInAt < $toExclusive ORDER BY v.CheckedInAt DESC, v.Id DESC",
            new Dictionary<string, object>
            {
                ["$fromInclusive"] = fromInclusive,
                ["$toExclusive"] = toExclusive
            });

    public bool Update(VisitorLog log, string now, string actor)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE VisitorLogs SET PersonName = $person, Phone = $phone, CheckedInAt = $checkedInAt,
                CheckedOutAt = $checkedOutAt, ModifiedAt = $now, ModifiedBy = $actor
            WHERE Id = $id
            """;
        command.Parameters.AddWithValue("$person", log.PersonName);
        command.Parameters.AddWithValue("$phone", log.Phone);
        command.Parameters.AddWithValue("$checkedInAt", log.CheckedInAt);
        command.Parameters.AddWithValue("$checkedOutAt", string.IsNullOrWhiteSpace(log.CheckedOutAt) ? DBNull.Value : log.CheckedOutAt);
        command.Parameters.AddWithValue("$now", now);
        command.Parameters.AddWithValue("$actor", actor);
        command.Parameters.AddWithValue("$id", log.Id);
        return command.ExecuteNonQuery() == 1;
    }

    private IReadOnlyList<VisitorLog> Query(string where, IReadOnlyDictionary<string, object>? parameters = null)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT v.Id, v.BuildingId, v.PersonName, v.Phone, v.CheckedInAt, v.CheckedOutAt, v.GuardUserId,
                u.FirstName, u.LastName
            FROM VisitorLogs v
            JOIN Users u ON u.Id = v.GuardUserId
            """ + where;
        if (parameters != null)
        {
            foreach (var parameter in parameters)
                command.Parameters.AddWithValue(parameter.Key, parameter.Value);
        }
        using var reader = command.ExecuteReader();
        var logs = new List<VisitorLog>();
        while (reader.Read())
        {
            logs.Add(new VisitorLog
            {
                Id = reader.GetInt32(0),
                BuildingId = reader.GetInt32(1),
                PersonName = reader.GetString(2),
                Phone = reader.GetString(3),
                CheckedInAt = reader.GetString(4),
                CheckedOutAt = reader.IsDBNull(5) ? "" : reader.GetString(5),
                GuardUserId = reader.GetInt32(6),
                GuardName = $"{reader.GetString(7)} {reader.GetString(8)}".Trim()
            });
        }
        return logs;
    }
}
