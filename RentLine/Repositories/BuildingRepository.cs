using Microsoft.Data.Sqlite;
using RentLine.Entities;

namespace RentLine.Repositories;

public sealed class BuildingRepository : IBuildingRepository
{
    private readonly SqliteConnectionFactory _connections;

    public BuildingRepository(SqliteConnectionFactory connections)
    {
        _connections = connections;
    }

    public Building? GetBuilding()
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Name, TimeZone, DueDay, GraceDays, FeeType, FeeAmount, CreatedAt, ModifiedAt FROM Buildings ORDER BY Id LIMIT 1";
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadBuilding(reader) : null;
    }

    public int InsertBuilding(Building building, string actor)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Buildings (Name, TimeZone, DueDay, GraceDays, FeeType, FeeAmount, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
            VALUES ($name, $timeZone, $dueDay, $graceDays, $feeType, $feeAmount, $now, $now, $actor, $actor);
            SELECT last_insert_rowid();
            """;
        AddBuildingParameters(command, building);
        command.Parameters.AddWithValue("$now", building.CreatedAt);
        command.Parameters.AddWithValue("$actor", actor);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public void UpdateBuilding(Building building, string actor)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Buildings SET Name = $name, TimeZone = $timeZone, DueDay = $dueDay, GraceDays = $graceDays,
                FeeType = $feeType, FeeAmount = $feeAmount, ModifiedAt = $modifiedAt, ModifiedBy = $actor
            WHERE Id = $id
            """;
        AddBuildingParameters(command, building);
        command.Parameters.AddWithValue("$id", building.Id);
        command.Parameters.AddWithValue("$modifiedAt", building.ModifiedAt);
        command.Parameters.AddWithValue("$actor", actor);
        command.ExecuteNonQuery();
    }

    public void DeleteBuilding(int id)
    {
        using var connection = _connections.Open();
        using var transaction = connection.BeginTransaction();
        using (var staff = connection.CreateCommand())
        {
            staff.Transaction = transaction;
            staff.CommandText = "DELETE FROM BuildingStaff WHERE BuildingId = $id";
            staff.Parameters.AddWithValue("$id", id);
            staff.ExecuteNonQuery();
        }

        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "DELETE FROM Buildings WHERE Id = $id";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
        transaction.Commit();
    }

    public IReadOnlyList<Flat> GetFlats(int buildingId)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, BuildingId, Floor, Number, MonthlyRent, Furnishing, Description, CreatedAt, ModifiedAt FROM Flats WHERE BuildingId = $buildingId";
        command.Parameters.AddWithValue("$buildingId", buildingId);
        using var reader = command.ExecuteReader();
        var flats = new List<Flat>();
        while (reader.Read()) flats.Add(ReadFlat(reader));
        return flats;
    }

    public Flat? GetFlat(int id)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, BuildingId, Floor, Number, MonthlyRent, Furnishing, Description, CreatedAt, ModifiedAt FROM Flats WHERE Id = $id";
        command.Parameters.AddWithValue("$id", id);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadFlat(reader) : null;
    }

    public bool FlatNumberExists(int buildingId, string number, int? exceptId = null)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT EXISTS(SELECT 1 FROM Flats WHERE BuildingId = $buildingId AND Number COLLATE NOCASE = $number AND ($exceptId IS NULL OR Id <> $exceptId))";
        command.Parameters.AddWithValue("$buildingId", buildingId);
        command.Parameters.AddWithValue("$number", number);
        command.Parameters.AddWithValue("$exceptId", exceptId is null ? DBNull.Value : exceptId.Value);
        return Convert.ToInt32(command.ExecuteScalar()) == 1;
    }

    public bool HasFlatHistory(int flatId)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT EXISTS(SELECT 1 FROM Stays WHERE FlatId = $flatId)
                OR EXISTS(SELECT 1 FROM OccupancyRequests WHERE FlatId = $flatId)
                OR EXISTS(SELECT 1 FROM Repairs WHERE FlatId = $flatId)
                OR EXISTS(SELECT 1 FROM Complaints WHERE FlatId = $flatId)
                OR EXISTS(SELECT 1 FROM GuestApprovals WHERE FlatId = $flatId)
                OR EXISTS(SELECT 1 FROM GateEntries WHERE FlatId = $flatId)
            """;
        command.Parameters.AddWithValue("$flatId", flatId);
        return Convert.ToInt32(command.ExecuteScalar()) == 1;
    }

    public int InsertFlat(Flat flat, string actor)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Flats (BuildingId, Floor, Number, MonthlyRent, Furnishing, Description, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
            VALUES ($buildingId, $floor, $number, $rent, $furnishing, $description, $now, $now, $actor, $actor);
            SELECT last_insert_rowid();
            """;
        AddFlatParameters(command, flat);
        command.Parameters.AddWithValue("$now", flat.CreatedAt);
        command.Parameters.AddWithValue("$actor", actor);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public void UpdateFlat(Flat flat, string actor)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE Flats SET Floor = $floor, Number = $number, MonthlyRent = $rent, Furnishing = $furnishing, Description = $description, ModifiedAt = $modifiedAt, ModifiedBy = $actor WHERE Id = $id";
        AddFlatParameters(command, flat);
        command.Parameters.AddWithValue("$id", flat.Id);
        command.Parameters.AddWithValue("$modifiedAt", flat.ModifiedAt);
        command.Parameters.AddWithValue("$actor", actor);
        command.ExecuteNonQuery();
    }

    public void DeleteFlat(int id)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Flats WHERE Id = $id";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    private static Building ReadBuilding(SqliteDataReader reader) => new()
    {
        Id = reader.GetInt32(0), Name = reader.GetString(1), TimeZone = reader.GetString(2),
        DueDay = reader.GetInt32(3), GraceDays = reader.GetInt32(4), FeeType = reader.GetString(5),
        FeeAmount = decimal.Parse(reader.GetString(6), System.Globalization.CultureInfo.InvariantCulture),
        CreatedAt = reader.GetString(7), ModifiedAt = reader.GetString(8)
    };

    private static Flat ReadFlat(SqliteDataReader reader) => new()
    {
        Id = reader.GetInt32(0), BuildingId = reader.GetInt32(1), Floor = reader.GetString(2),
        Number = reader.GetString(3), MonthlyRent = decimal.Parse(reader.GetString(4), System.Globalization.CultureInfo.InvariantCulture),
        Furnishing = reader.GetString(5), Description = reader.GetString(6),
        CreatedAt = reader.GetString(7), ModifiedAt = reader.GetString(8)
    };

    private static void AddBuildingParameters(SqliteCommand command, Building building)
    {
        command.Parameters.AddWithValue("$name", building.Name);
        command.Parameters.AddWithValue("$timeZone", building.TimeZone);
        command.Parameters.AddWithValue("$dueDay", building.DueDay);
        command.Parameters.AddWithValue("$graceDays", building.GraceDays);
        command.Parameters.AddWithValue("$feeType", building.FeeType);
        command.Parameters.AddWithValue("$feeAmount", building.FeeAmount.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    private static void AddFlatParameters(SqliteCommand command, Flat flat)
    {
        command.Parameters.AddWithValue("$buildingId", flat.BuildingId);
        command.Parameters.AddWithValue("$floor", flat.Floor);
        command.Parameters.AddWithValue("$number", flat.Number);
        command.Parameters.AddWithValue("$rent", flat.MonthlyRent.ToString(System.Globalization.CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$furnishing", flat.Furnishing);
        command.Parameters.AddWithValue("$description", flat.Description);
    }
}
