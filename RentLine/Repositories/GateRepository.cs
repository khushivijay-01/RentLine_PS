using Microsoft.Data.Sqlite;
using RentLine.Entities;

namespace RentLine.Repositories;

public sealed class GateRepository : IGateRepository
{
    private readonly SqliteConnectionFactory _connections;

    public GateRepository(SqliteConnectionFactory connections)
    {
        _connections = connections;
    }

    public int InsertGuest(GuestApproval approval, string now, string actor)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO GuestApprovals
                (FlatId, StayId, TenantUserId, GuestName, Phone, Date, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
            VALUES ($flatId, $stayId, $tenantUserId, $guestName, $phone, $date, $now, $now, $actor, $actor);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("$flatId", approval.FlatId);
        command.Parameters.AddWithValue("$stayId", approval.StayId);
        command.Parameters.AddWithValue("$tenantUserId", approval.TenantUserId);
        command.Parameters.AddWithValue("$guestName", approval.GuestName);
        command.Parameters.AddWithValue("$phone", approval.Phone);
        command.Parameters.AddWithValue("$date", approval.Date);
        command.Parameters.AddWithValue("$now", now);
        command.Parameters.AddWithValue("$actor", actor);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public GuestApproval? GetGuest(int id) => QueryGuests(" WHERE g.Id = $id", "$id", id).FirstOrDefault();

    public IReadOnlyList<GuestApproval> GetGuests(int? tenantUserId) =>
        tenantUserId == null
            ? QueryGuests(" ORDER BY g.Date DESC, g.Id DESC")
            : QueryGuests(" WHERE g.TenantUserId = $tenantUserId ORDER BY g.Date DESC, g.Id DESC", "$tenantUserId", tenantUserId.Value);

    public GuestApproval? FindApproval(int flatId, string guestName, string date)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT g.Id, g.FlatId, g.StayId, g.TenantUserId, g.GuestName, g.Phone, g.Date, f.Number
            FROM GuestApprovals g
            JOIN Flats f ON f.Id = g.FlatId
            WHERE g.FlatId = $flatId AND lower(g.GuestName) = lower($guestName) AND g.Date = $date
            LIMIT 1
            """;
        command.Parameters.AddWithValue("$flatId", flatId);
        command.Parameters.AddWithValue("$guestName", guestName);
        command.Parameters.AddWithValue("$date", date);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadGuest(reader) : null;
    }

    public bool UpdateGuest(int id, string guestName, string phone, string date, string now, string actor)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE GuestApprovals SET GuestName = $guestName, Phone = $phone, Date = $date, ModifiedAt = $now, ModifiedBy = $actor
            WHERE Id = $id
            """;
        command.Parameters.AddWithValue("$guestName", guestName);
        command.Parameters.AddWithValue("$phone", phone);
        command.Parameters.AddWithValue("$date", date);
        command.Parameters.AddWithValue("$now", now);
        command.Parameters.AddWithValue("$actor", actor);
        command.Parameters.AddWithValue("$id", id);
        return command.ExecuteNonQuery() == 1;
    }

    public bool DeleteGuest(int id) => Delete("DELETE FROM GuestApprovals WHERE Id = $id", id);

    public int InsertEntry(GateEntry entry, string actor)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO GateEntries
                (BuildingId, FlatId, PersonName, Kind, Direction, EnteredAt, GuardUserId,
                 CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
            VALUES ($buildingId, $flatId, $person, $kind, $direction, $enteredAt, $guardUserId,
                    $enteredAt, $enteredAt, $actor, $actor);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("$buildingId", entry.BuildingId);
        command.Parameters.AddWithValue("$flatId", entry.FlatId);
        command.Parameters.AddWithValue("$person", entry.PersonName);
        command.Parameters.AddWithValue("$kind", entry.Kind);
        command.Parameters.AddWithValue("$direction", entry.Direction);
        command.Parameters.AddWithValue("$enteredAt", entry.EnteredAt);
        command.Parameters.AddWithValue("$guardUserId", entry.GuardUserId);
        command.Parameters.AddWithValue("$actor", actor);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public GateEntry? GetEntry(int id) => QueryEntries(" WHERE e.Id = $id", "$id", id).FirstOrDefault();

    public IReadOnlyList<GateEntry> GetEntries() => QueryEntries(" ORDER BY e.EnteredAt DESC, e.Id DESC");

    public IReadOnlyList<GateEntry> GetEntriesForFlat(int flatId) =>
        QueryEntries(" WHERE e.FlatId = $flatId ORDER BY e.EnteredAt DESC, e.Id DESC", "$flatId", flatId);

    public bool UpdateEntry(int id, string personName, string kind, string direction, string now, string actor)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE GateEntries SET PersonName = $person, Kind = $kind, Direction = $direction,
                ModifiedAt = $now, ModifiedBy = $actor
            WHERE Id = $id
            """;
        command.Parameters.AddWithValue("$person", personName);
        command.Parameters.AddWithValue("$kind", kind);
        command.Parameters.AddWithValue("$direction", direction);
        command.Parameters.AddWithValue("$now", now);
        command.Parameters.AddWithValue("$actor", actor);
        command.Parameters.AddWithValue("$id", id);
        return command.ExecuteNonQuery() == 1;
    }

    public bool DeleteEntry(int id) => Delete("DELETE FROM GateEntries WHERE Id = $id", id);

    private IReadOnlyList<GuestApproval> QueryGuests(string where, string? parameter = null, object? value = null)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT g.Id, g.FlatId, g.StayId, g.TenantUserId, g.GuestName, g.Phone, g.Date, f.Number
            FROM GuestApprovals g
            JOIN Flats f ON f.Id = g.FlatId
            """ + where;
        if (parameter != null) command.Parameters.AddWithValue(parameter, value);
        using var reader = command.ExecuteReader();
        var guests = new List<GuestApproval>();
        while (reader.Read()) guests.Add(ReadGuest(reader));
        return guests;
    }

    private IReadOnlyList<GateEntry> QueryEntries(string where, string? parameter = null, object? value = null)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT e.Id, e.BuildingId, e.FlatId, e.PersonName, e.Kind, e.Direction, e.EnteredAt, e.GuardUserId,
                f.Number, u.FirstName, u.LastName
            FROM GateEntries e
            JOIN Flats f ON f.Id = e.FlatId
            JOIN Users u ON u.Id = e.GuardUserId
            """ + where;
        if (parameter != null) command.Parameters.AddWithValue(parameter, value);
        using var reader = command.ExecuteReader();
        var entries = new List<GateEntry>();
        while (reader.Read())
        {
            entries.Add(new GateEntry
            {
                Id = reader.GetInt32(0),
                BuildingId = reader.GetInt32(1),
                FlatId = reader.GetInt32(2),
                PersonName = reader.GetString(3),
                Kind = reader.GetString(4),
                Direction = reader.GetString(5),
                EnteredAt = reader.GetString(6),
                GuardUserId = reader.GetInt32(7),
                FlatNumber = reader.GetString(8),
                GuardName = $"{reader.GetString(9)} {reader.GetString(10)}".Trim()
            });
        }
        return entries;
    }

    private bool Delete(string sql, int id)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("$id", id);
        return command.ExecuteNonQuery() == 1;
    }

    private static GuestApproval ReadGuest(SqliteDataReader reader) => new()
    {
        Id = reader.GetInt32(0),
        FlatId = reader.GetInt32(1),
        StayId = reader.GetInt32(2),
        TenantUserId = reader.GetInt32(3),
        GuestName = reader.GetString(4),
        Phone = reader.GetString(5),
        Date = reader.GetString(6),
        FlatNumber = reader.GetString(7)
    };
}
