using Microsoft.Data.Sqlite;

namespace RentLine.Repositories;

public sealed class DatabaseInitializer
{
    private readonly SqliteConnectionFactory _connections;

    public DatabaseInitializer(SqliteConnectionFactory connections)
    {
        _connections = connections;
    }

    public void CreateTables()
    {
        using var connection = _connections.Open();
        var currentVersion = ReadSchemaVersion(connection);
        if (currentVersion == DatabaseSchema.Version)
        {
            return;
        }

        if (currentVersion != 0 || HasUserTables(connection))
        {
            throw new InvalidOperationException("The database schema is out of date.");
        }

        CreateSchema(connection);
        WriteSchemaVersion(connection);
    }

    private static int ReadSchemaVersion(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA user_version;";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static bool HasUserTables(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COUNT(*)
            FROM sqlite_master
            WHERE type = 'table' AND name NOT LIKE 'sqlite_%';
            """;
        return Convert.ToInt32(command.ExecuteScalar()) > 0;
    }

    private static void CreateSchema(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = DatabaseSchema.CreateTables;
        command.ExecuteNonQuery();
    }

    private static void WriteSchemaVersion(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA user_version = {DatabaseSchema.Version};";
        command.ExecuteNonQuery();
    }
}
