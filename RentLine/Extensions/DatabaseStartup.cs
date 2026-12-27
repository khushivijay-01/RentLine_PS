using RentLine.Repositories;

namespace RentLine.Extensions;

public static class DatabaseStartup
{
    public static DatabaseInitializer CreateInitializer()
    {
        var databasePath = Path.Combine(AppContext.BaseDirectory, "rentline.db");
        var connections = new SqliteConnectionFactory(databasePath);
        return new DatabaseInitializer(connections);
    }
}
