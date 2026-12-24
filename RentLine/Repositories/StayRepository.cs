using System.Globalization;
using Microsoft.Data.Sqlite;
using RentLine.Entities;

namespace RentLine.Repositories;

public sealed class StayRepository : IStayRepository
{
    private const string StaySelect = """
        SELECT s.Id, s.FlatId, s.TenantUserId, s.MoveIn, s.MoveOut, s.IsCurrent,
            f.Number, f.Floor, u.FirstName, u.LastName, u.Email, f.MonthlyRent
        FROM Stays s
        JOIN Flats f ON f.Id = s.FlatId
        JOIN Users u ON u.Id = s.TenantUserId
        """;

    private readonly SqliteConnectionFactory _connections;

    public StayRepository(SqliteConnectionFactory connections)
    {
        _connections = connections;
    }

    public Stay? GetById(int stayId) => QueryOne(StaySelect + " WHERE s.Id = $id", "$id", stayId);

    public Stay? GetCurrentByFlatId(int flatId) =>
        QueryOne(StaySelect + " WHERE s.FlatId = $id AND s.IsCurrent = 1", "$id", flatId);

    public Stay? GetCurrentByTenantId(int tenantUserId) =>
        QueryOne(StaySelect + " WHERE s.TenantUserId = $id AND s.IsCurrent = 1", "$id", tenantUserId);

    public Stay? GetCurrentByFlatNumber(string flatNumber) =>
        QueryOne(StaySelect + " WHERE f.Number = $number AND s.IsCurrent = 1", "$number", flatNumber);

    public IReadOnlyList<Stay> GetCurrentStays() => QueryMany(StaySelect + " WHERE s.IsCurrent = 1 ORDER BY f.Number");

    public IReadOnlyList<Stay> GetStaysForTenant(int tenantUserId) =>
        QueryMany(StaySelect + " WHERE s.TenantUserId = $id ORDER BY s.Id", "$id", tenantUserId);

    public IReadOnlyList<Stay> GetAllStays() => QueryMany(StaySelect + " ORDER BY s.Id");

    public bool CloseStay(int stayId, string moveOutDate, string now, string actor)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Stays SET MoveOut = $moveOut, IsCurrent = 0, ModifiedAt = $now, ModifiedBy = $actor
            WHERE Id = $stayId AND IsCurrent = 1
            """;
        command.Parameters.AddWithValue("$moveOut", moveOutDate);
        command.Parameters.AddWithValue("$now", now);
        command.Parameters.AddWithValue("$actor", actor);
        command.Parameters.AddWithValue("$stayId", stayId);
        return command.ExecuteNonQuery() == 1;
    }

    private Stay? QueryOne(string sql, string parameter, object value)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue(parameter, value);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadStay(reader) : null;
    }

    private IReadOnlyList<Stay> QueryMany(string sql, string? parameter = null, object? value = null)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        if (parameter != null) command.Parameters.AddWithValue(parameter, value);
        using var reader = command.ExecuteReader();
        var stays = new List<Stay>();
        while (reader.Read()) stays.Add(ReadStay(reader));
        return stays;
    }

    private static Stay ReadStay(SqliteDataReader reader) => new(
        reader.GetInt32(0),
        reader.GetInt32(1),
        reader.GetInt32(2),
        reader.GetString(3),
        reader.IsDBNull(4) ? null : reader.GetString(4),
        reader.GetInt32(5) == 1,
        reader.GetString(6),
        reader.GetString(7),
        reader.GetString(8),
        reader.GetString(9),
        reader.GetString(10),
        decimal.Parse(reader.GetString(11), CultureInfo.InvariantCulture));
}
