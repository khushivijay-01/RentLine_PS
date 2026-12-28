using Microsoft.Data.Sqlite;
using RentLine.Entities;
using RentLine.Helpers;

namespace RentLine.Repositories;

public sealed class RepairRepository : IRepairRepository
{
    private const string SelectSql = """
        SELECT r.Id, r.StayId, r.FlatId, r.ComplaintId, r.Category, r.Status, f.Number,
            u.FirstName, u.LastName, a.WorkerName, a.Phone, a.ScheduledAt
        FROM Repairs r
        JOIN Flats f ON f.Id = r.FlatId
        JOIN Stays s ON s.Id = r.StayId
        JOIN Users u ON u.Id = s.TenantUserId
        LEFT JOIN RepairAssignments a ON a.RepairId = r.Id
        """;

    private readonly SqliteConnectionFactory _connections;

    public RepairRepository(SqliteConnectionFactory connections)
    {
        _connections = connections;
    }

    public int Insert(Repair repair, string now, string actor)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Repairs
                (StayId, FlatId, ComplaintId, Category, Status, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
            VALUES ($stayId, $flatId, $complaintId, $category, $status, $now, $now, $actor, $actor);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("$stayId", repair.StayId);
        command.Parameters.AddWithValue("$flatId", repair.FlatId);
        command.Parameters.AddWithValue("$complaintId", repair.ComplaintId.HasValue ? repair.ComplaintId.Value : DBNull.Value);
        command.Parameters.AddWithValue("$category", repair.Category);
        command.Parameters.AddWithValue("$status", repair.Status);
        command.Parameters.AddWithValue("$now", now);
        command.Parameters.AddWithValue("$actor", actor);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public Repair? GetById(int id) => Query(SelectSql + " WHERE r.Id = $id", "$id", id).FirstOrDefault();

    public Repair? GetByComplaintId(int complaintId) =>
        Query(SelectSql + " WHERE r.ComplaintId = $complaintId ORDER BY r.Id DESC LIMIT 1", "$complaintId", complaintId).FirstOrDefault();

    public IReadOnlyList<Repair> GetAll() => Query(SelectSql + " ORDER BY r.Id DESC");

    public IReadOnlyList<Repair> GetForStay(int stayId) =>
        Query(SelectSql + " WHERE r.StayId = $stayId ORDER BY r.Id DESC", "$stayId", stayId);

    public bool SaveStatus(Repair repair, string now, string actor)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE Repairs SET Status = $status, ModifiedAt = $now, ModifiedBy = $actor WHERE Id = $id";
        command.Parameters.AddWithValue("$status", repair.Status);
        command.Parameters.AddWithValue("$now", now);
        command.Parameters.AddWithValue("$actor", actor);
        command.Parameters.AddWithValue("$id", repair.Id);
        return command.ExecuteNonQuery() == 1;
    }

    public void SaveAssignment(RepairAssignment assignment, string now, string actor)
    {
        using var connection = _connections.Open();
        using var existing = connection.CreateCommand();
        existing.CommandText = "SELECT Id FROM RepairAssignments WHERE RepairId = $repairId";
        existing.Parameters.AddWithValue("$repairId", assignment.RepairId);
        var currentId = existing.ExecuteScalar();
        using var command = connection.CreateCommand();
        if (currentId == null)
        {
            command.CommandText = """
                INSERT INTO RepairAssignments
                    (RepairId, WorkerName, Phone, FlatNumber, ScheduledAt, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
                VALUES ($repairId, $worker, $phone, $flat, $scheduledAt, $now, $now, $actor, $actor)
                """;
        }
        else
        {
            command.CommandText = """
                UPDATE RepairAssignments SET WorkerName = $worker, Phone = $phone, FlatNumber = $flat,
                    ScheduledAt = $scheduledAt, ModifiedAt = $now, ModifiedBy = $actor
                WHERE RepairId = $repairId
                """;
        }
        command.Parameters.AddWithValue("$repairId", assignment.RepairId);
        command.Parameters.AddWithValue("$worker", assignment.WorkerName);
        command.Parameters.AddWithValue("$phone", assignment.Phone);
        command.Parameters.AddWithValue("$flat", assignment.FlatNumber);
        command.Parameters.AddWithValue("$scheduledAt", assignment.ScheduledAt);
        command.Parameters.AddWithValue("$now", now);
        command.Parameters.AddWithValue("$actor", actor);
        command.ExecuteNonQuery();
    }

    public RepairAssignment? GetAssignment(int repairId)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, RepairId, WorkerName, Phone, FlatNumber, ScheduledAt
            FROM RepairAssignments WHERE RepairId = $repairId
            """;
        command.Parameters.AddWithValue("$repairId", repairId);
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return null;
        return new RepairAssignment
        {
            Id = reader.GetInt32(0),
            RepairId = reader.GetInt32(1),
            WorkerName = reader.GetString(2),
            Phone = reader.GetString(3),
            FlatNumber = reader.GetString(4),
            ScheduledAt = reader.GetString(5)
        };
    }

    public bool HasAssignmentOnDate(int flatId, string date)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT EXISTS(
                SELECT 1 FROM RepairAssignments a
                JOIN Repairs r ON r.Id = a.RepairId
                WHERE r.FlatId = $flatId AND substr(a.ScheduledAt, 1, 10) = $date
                    AND r.Status IN ($assigned, $scheduled, $inProgress))
            """;
        command.Parameters.AddWithValue("$flatId", flatId);
        command.Parameters.AddWithValue("$date", date);
        command.Parameters.AddWithValue("$assigned", RepairStatuses.Assigned);
        command.Parameters.AddWithValue("$scheduled", RepairStatuses.Scheduled);
        command.Parameters.AddWithValue("$inProgress", RepairStatuses.InProgress);
        return Convert.ToInt32(command.ExecuteScalar()) == 1;
    }

    public bool Delete(int id)
    {
        using var connection = _connections.Open();
        using var assignment = connection.CreateCommand();
        assignment.CommandText = "DELETE FROM RepairAssignments WHERE RepairId = $id";
        assignment.Parameters.AddWithValue("$id", id);
        assignment.ExecuteNonQuery();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Repairs WHERE Id = $id";
        command.Parameters.AddWithValue("$id", id);
        return command.ExecuteNonQuery() == 1;
    }

    private IReadOnlyList<Repair> Query(string sql, string? parameter = null, object? value = null)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        if (parameter != null) command.Parameters.AddWithValue(parameter, value);
        using var reader = command.ExecuteReader();
        var repairs = new List<Repair>();
        while (reader.Read())
        {
            repairs.Add(new Repair(
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetInt32(2),
                reader.IsDBNull(3) ? null : reader.GetInt32(3),
                reader.GetString(4),
                reader.GetString(5),
                reader.GetString(6),
                $"{reader.GetString(7)} {reader.GetString(8)}".Trim(),
                reader.IsDBNull(9) ? null : reader.GetString(9),
                reader.IsDBNull(10) ? null : reader.GetString(10),
                reader.IsDBNull(11) ? null : reader.GetString(11)));
        }
        return repairs;
    }
}
