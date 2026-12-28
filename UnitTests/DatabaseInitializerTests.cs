using Microsoft.Data.Sqlite;
using RentLine.Repositories;

namespace UnitTests;

[TestClass]
public sealed class DatabaseInitializerTests
{
    private static readonly string[] ExpectedTables =
    [
        "AuditLogs",
        "BuildingStaff",
        "Buildings",
        "Complaints",
        "EmailLog",
        "Flats",
        "GateEntries",
        "GuestApprovals",
        "LedgerLines",
        "OccupancyRequests",
        "PaymentReceipts",
        "RepairAssignments",
        "Repairs",
        "Roles",
        "Stays",
        "TenantApplications",
        "Users",
        "VisitorLogs"
    ];

    [TestMethod]
    public void CreateTables_TempDatabase_CreatesAllEighteenTables()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"rentline-{Guid.NewGuid():N}.db");
        try
        {
            var connections = new SqliteConnectionFactory(databasePath);
            new DatabaseInitializer(connections).CreateTables();

            using var connection = connections.Open();
            var tables = ReadTableNames(connection);

            CollectionAssert.AreEqual(ExpectedTables, tables);
        }
        finally
        {
            DeleteDatabase(databasePath);
        }
    }

    [TestMethod]
    public void CreateTables_TempDatabase_StoresPaymentAmountAndIdempotencyKey()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"rentline-{Guid.NewGuid():N}.db");
        try
        {
            var connections = new SqliteConnectionFactory(databasePath);
            new DatabaseInitializer(connections).CreateTables();

            using var connection = connections.Open();
            var columns = ReadPaymentReceiptColumns(connection);

            CollectionAssert.Contains(columns, "Amount");
            CollectionAssert.Contains(columns, "IdempotencyKey");
        }
        finally
        {
            DeleteDatabase(databasePath);
        }
    }

    private static List<string> ReadTableNames(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT name
            FROM sqlite_master
            WHERE type = 'table' AND name NOT LIKE 'sqlite_%'
            ORDER BY name;
            """;
        using var reader = command.ExecuteReader();
        var tables = new List<string>();
        while (reader.Read())
        {
            tables.Add(reader.GetString(0));
        }

        return tables;
    }

    private static List<string> ReadPaymentReceiptColumns(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA table_info(PaymentReceipts);";
        using var reader = command.ExecuteReader();
        var columns = new List<string>();
        while (reader.Read())
        {
            columns.Add(reader.GetString(1));
        }

        return columns;
    }

    private static void DeleteDatabase(string databasePath)
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(databasePath))
        {
            File.Delete(databasePath);
        }
    }
}
