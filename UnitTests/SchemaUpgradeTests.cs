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
    public void CreateTables_RepairWithoutComplaintId_LinksMatchingComplaint()
    {
        var directory = Path.Combine(Path.GetTempPath(), "rentline-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var databasePath = Path.Combine(directory, "rentline.db");

        try
        {
            var connections = new SqliteConnectionFactory(databasePath);
            new DatabaseInitializer(connections).CreateTables();

            using (var connection = connections.Open())
            {
                using var insert = connection.CreateCommand();
                insert.CommandText = """
                    INSERT INTO Complaints
                        (Id, StayId, FlatId, Category, Description, Status, LinkedComplaintId, SubmittedAt,
                         CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
                    VALUES
                        (1, 1, 1, 'MAINTENANCE', 'Kitchen tap is leaking', 'OPEN', NULL, '2026-12-20T08:00:00.0000000Z',
                         '2026-12-20T08:00:00.0000000Z', '2026-12-20T08:00:00.0000000Z', 'asha@example.com', 'asha@example.com');
                    INSERT INTO Repairs
                        (Id, StayId, FlatId, ComplaintId, Category, Status, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
                    VALUES
                        (1, 1, 1, NULL, 'MAINTENANCE', 'ASSIGNED', '2026-12-22T05:30:18.8374481Z',
                         '2026-12-22T05:30:18.8374481Z', 'manager@example.com', 'manager@example.com');
                    """;
                insert.ExecuteNonQuery();
            }

            new DatabaseInitializer(connections).CreateTables();

            using var upgraded = connections.Open();
            using var check = upgraded.CreateCommand();
            check.CommandText = "SELECT ComplaintId FROM Repairs WHERE Id = 1";
            var complaintId = Convert.ToInt32(check.ExecuteScalar());

            Assert.AreEqual(1, complaintId);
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
    public void CreateTables_OnlyLinkedComplaint_LeavesRepairComplaintIdEmpty()
    {
        var directory = Path.Combine(Path.GetTempPath(), "rentline-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var databasePath = Path.Combine(directory, "rentline.db");

        try
        {
            var connections = new SqliteConnectionFactory(databasePath);
            new DatabaseInitializer(connections).CreateTables();

            using (var connection = connections.Open())
            {
                using var insert = connection.CreateCommand();
                insert.CommandText = """
                    INSERT INTO Complaints
                        (Id, StayId, FlatId, Category, Description, Status, LinkedComplaintId, SubmittedAt,
                         CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
                    VALUES
                        (3, 1, 1, 'MAINTENANCE', 'Kitchen tap is leaking', 'LINKED', 1, '2026-12-20T08:00:00.0000000Z',
                         '2026-12-20T08:00:00.0000000Z', '2026-12-20T08:00:00.0000000Z', 'asha@example.com', 'asha@example.com');
                    INSERT INTO Repairs
                        (Id, StayId, FlatId, ComplaintId, Category, Status, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
                    VALUES
                        (1, 1, 1, NULL, 'MAINTENANCE', 'ASSIGNED', '2026-12-22T05:30:18.8374481Z',
                         '2026-12-22T05:30:18.8374481Z', 'manager@example.com', 'manager@example.com');
                    """;
                insert.ExecuteNonQuery();
            }

            new DatabaseInitializer(connections).CreateTables();

            using var upgraded = connections.Open();
            using var check = upgraded.CreateCommand();
            check.CommandText = "SELECT ComplaintId FROM Repairs WHERE Id = 1";
            var complaintId = check.ExecuteScalar();

            Assert.AreEqual(DBNull.Value, complaintId);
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
