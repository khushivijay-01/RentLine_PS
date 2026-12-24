using Microsoft.Data.Sqlite;
using RentLine.Entities;

namespace RentLine.Repositories;

public sealed class BuildingStaffRepository : IBuildingStaffRepository
{
    private readonly SqliteConnectionFactory _connections;

    public BuildingStaffRepository(SqliteConnectionFactory connections)
    {
        _connections = connections;
    }

    public IReadOnlyList<BuildingStaff> GetAssignments(int buildingId)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT BuildingId, UserId, RoleId, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy
            FROM BuildingStaff
            WHERE BuildingId = $buildingId
            ORDER BY RoleId, UserId
            """;
        command.Parameters.AddWithValue("$buildingId", buildingId);
        using var reader = command.ExecuteReader();
        var assignments = new List<BuildingStaff>();
        while (reader.Read()) assignments.Add(ReadAssignment(reader));
        return assignments;
    }

    public bool AssignmentExists(int buildingId, int userId)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT EXISTS(SELECT 1 FROM BuildingStaff WHERE BuildingId = $buildingId AND UserId = $userId)";
        command.Parameters.AddWithValue("$buildingId", buildingId);
        command.Parameters.AddWithValue("$userId", userId);
        return Convert.ToInt32(command.ExecuteScalar()) == 1;
    }

    public bool InsertAssignment(BuildingStaff assignment)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO BuildingStaff (BuildingId, UserId, RoleId, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
            VALUES ($buildingId, $userId, $roleId, $createdAt, $modifiedAt, $createdBy, $modifiedBy)
            ON CONFLICT(BuildingId, UserId) DO NOTHING
            """;
        command.Parameters.AddWithValue("$buildingId", assignment.BuildingId);
        command.Parameters.AddWithValue("$userId", assignment.UserId);
        command.Parameters.AddWithValue("$roleId", assignment.RoleId);
        command.Parameters.AddWithValue("$createdAt", assignment.CreatedAt);
        command.Parameters.AddWithValue("$modifiedAt", assignment.ModifiedAt);
        command.Parameters.AddWithValue("$createdBy", assignment.CreatedBy);
        command.Parameters.AddWithValue("$modifiedBy", assignment.ModifiedBy);
        return command.ExecuteNonQuery() == 1;
    }

    public void DeleteAssignment(int buildingId, int userId)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM BuildingStaff WHERE BuildingId = $buildingId AND UserId = $userId";
        command.Parameters.AddWithValue("$buildingId", buildingId);
        command.Parameters.AddWithValue("$userId", userId);
        command.ExecuteNonQuery();
    }

    private static BuildingStaff ReadAssignment(SqliteDataReader reader) => new()
    {
        BuildingId = reader.GetInt32(0),
        UserId = reader.GetInt32(1),
        RoleId = reader.GetInt32(2),
        CreatedAt = reader.GetString(3),
        ModifiedAt = reader.GetString(4),
        CreatedBy = reader.GetString(5),
        ModifiedBy = reader.GetString(6)
    };
}
