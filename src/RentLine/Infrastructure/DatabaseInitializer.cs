namespace RentLine.Infrastructure;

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
        using var command = connection.CreateCommand();
        command.CommandText = DatabaseSchema.CreateTables;
        command.ExecuteNonQuery();
    }
}
