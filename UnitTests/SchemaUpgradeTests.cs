using Microsoft.Data.Sqlite;
using RentLine.Repositories;

namespace UnitTests;

[TestClass]
public sealed class SchemaUpgradeTests
{
    [TestMethod]
    public void CreateTables_OldEmailLogWithoutBody_AddsBodyColumn()
    {
        var directory = Path.Combine(Path.GetTempPath(), "rentline-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var databasePath = Path.Combine(directory, "rentline.db");

        try
        {
            using (var connection = new SqliteConnection($"Data Source={databasePath};Pooling=false"))
            {
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText = """
                    CREATE TABLE EmailLog (
                        Id INTEGER PRIMARY KEY,
                        RecipientRole TEXT NOT NULL,
                        RecipientEmail TEXT NOT NULL,
                        Subject TEXT NOT NULL,
                        RelatedId INTEGER,
                        SentAt TEXT NOT NULL,
                        Result TEXT NOT NULL
                    );
                    """;
                command.ExecuteNonQuery();
            }

            var connections = new SqliteConnectionFactory(databasePath);
            new DatabaseInitializer(connections).CreateTables();

            using var upgraded = connections.Open();
            using var check = upgraded.CreateCommand();
            check.CommandText = "PRAGMA table_info(EmailLog)";
            using var reader = check.ExecuteReader();
            var columns = new List<string>();
            while (reader.Read())
            {
                columns.Add(reader.GetString(1));
            }

            CollectionAssert.Contains(columns, "Body");
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [TestMethod]
    public void Open_NewDatabase_UsesWalJournalMode()
    {
        var directory = Path.Combine(Path.GetTempPath(), "rentline-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var databasePath = Path.Combine(directory, "rentline.db");

        try
        {
            var connections = new SqliteConnectionFactory(databasePath);
            using var connection = connections.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA journal_mode";
            var mode = Convert.ToString(command.ExecuteScalar());

            Assert.AreEqual("wal", mode);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }
}
