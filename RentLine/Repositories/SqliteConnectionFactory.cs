using Microsoft.Data.Sqlite;

namespace RentLine.Repositories;

public sealed class SqliteConnectionFactory
{
    private const int BusyTimeoutMilliseconds = 5000;
    private readonly string _connectionString;

    public SqliteConnectionFactory(string databasePath)
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Pooling = false,
            DefaultTimeout = 5
        };
        _connectionString = builder.ToString();
    }

    public SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        ApplySharedAccess(connection);
        return connection;
    }

    private static void ApplySharedAccess(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"""
            PRAGMA foreign_keys = ON;
            PRAGMA journal_mode=WAL;
            PRAGMA busy_timeout={BusyTimeoutMilliseconds};
            PRAGMA synchronous=NORMAL;
            """;
        command.ExecuteNonQuery();
    }
}
