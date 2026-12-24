using Microsoft.Data.Sqlite;
using RentLine.Helpers;

namespace RentLine.Repositories;

public sealed class DatabaseInitializer
{
    private static readonly string[] AuditTables =
    [
        "Roles", "Users", "Buildings", "BuildingStaff", "Flats", "Stays", "OccupancyRequests", "TenantApplications",
        "LedgerLines", "PaymentReceipts", "Repairs", "RepairAssignments", "GuestApprovals",
        "Complaints", "GateEntries", "VisitorLogs", "EmailLog", "AuditLogs"
    ];

    private readonly SqliteConnectionFactory _connections;

    public DatabaseInitializer(SqliteConnectionFactory connections)
    {
        _connections = connections;
    }

    public void CreateTables()
    {
        using var connection = _connections.Open();
        ReplaceLegacyUsersTable(connection);
        Execute(connection, DatabaseSchema.CreateTables);
        SeedRoles(connection);
        UpgradeUsersTable(connection);
        UpgradeEmailLogTable(connection);
        UpgradeTenantApplicationsTable(connection);
        AddAuditColumns(connection);
        UpgradeWorkflowTables(connection);
        Execute(connection, """
            CREATE UNIQUE INDEX IF NOT EXISTS IX_Ledger_ChargeStayPeriod
                ON LedgerLines(StayId, Period) WHERE Type = 'CHARGE' AND Period IS NOT NULL;
            CREATE UNIQUE INDEX IF NOT EXISTS IX_Ledger_LateFeeCharge
                ON LedgerLines(ChargeLineId) WHERE Type = 'LATE_FEE' AND ChargeLineId IS NOT NULL;
            """);
        MigrateUsersRoleToRoleId(connection);
        MigrateBuildingStaffRoleToRoleId(connection);
        MigrateActorColumnsToEmail(connection);
    }

    private static void ReplaceLegacyUsersTable(SqliteConnection connection)
    {
        if (!HasTable(connection, "Users") || !HasColumn(connection, "Users", "Name"))
        {
            return;
        }

        Execute(connection, """
            CREATE TABLE Users_new (
                Id INTEGER PRIMARY KEY,
                FirstName TEXT NOT NULL,
                LastName TEXT NOT NULL,
                Email TEXT NOT NULL UNIQUE,
                Phone TEXT NOT NULL,
                PasswordHash TEXT NOT NULL,
                Role TEXT NOT NULL,
                Verified INTEGER NOT NULL,
                VerificationToken TEXT,
                VerificationExpiry TEXT,
                CreatedAt TEXT NOT NULL,
                ModifiedAt TEXT NOT NULL,
                CreatedBy INTEGER NOT NULL,
                ModifiedBy INTEGER NOT NULL
            );
            INSERT INTO Users_new (
                Id, FirstName, LastName, Email, Phone, PasswordHash, Role, Verified,
                CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
            SELECT Id, Name, '', Email, '', PasswordHash, Role, 1,
                datetime('now'), datetime('now'), Id, Id
            FROM Users;
            DROP TABLE Users;
            ALTER TABLE Users_new RENAME TO Users;
            """);
    }

    private static void SeedRoles(SqliteConnection connection)
    {
        InsertRoleIfMissing(connection, RoleIds.Owner, RoleNames.Owner);
        InsertRoleIfMissing(connection, RoleIds.Manager, RoleNames.Manager);
        InsertRoleIfMissing(connection, RoleIds.Tenant, RoleNames.Tenant);
        InsertRoleIfMissing(connection, RoleIds.Guard, RoleNames.Guard);
    }

    private static void InsertRoleIfMissing(SqliteConnection connection, int id, string name)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT OR IGNORE INTO Roles (Id, Name, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
            VALUES ($id, $name, datetime('now'), datetime('now'), 'system', 'system')
            """;
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$name", name);
        command.ExecuteNonQuery();
    }

    private static void UpgradeUsersTable(SqliteConnection connection)
    {
        AddColumnIfMissing(connection, "Users", "FirstName", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "Users", "LastName", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "Users", "Phone", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "Users", "Verified", "INTEGER NOT NULL DEFAULT 0");
        AddColumnIfMissing(connection, "Users", "VerificationToken", "TEXT");
        AddColumnIfMissing(connection, "Users", "VerificationExpiry", "TEXT");
        AddColumnIfMissing(connection, "Users", "RefreshToken", "TEXT");
        AddColumnIfMissing(connection, "Users", "RefreshTokenExpiry", "TEXT");
        AddColumnIfMissing(connection, "Users", "ResetToken", "TEXT");
        AddColumnIfMissing(connection, "Users", "ResetExpiry", "TEXT");
    }

    private static void UpgradeWorkflowTables(SqliteConnection connection)
    {
        AddColumnIfMissing(connection, "Flats", "Furnishing", "TEXT NOT NULL DEFAULT 'UNFURNISHED'");
        AddColumnIfMissing(connection, "Flats", "Description", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "OccupancyRequests", "MoveDate", "TEXT");
        AddColumnIfMissing(connection, "OccupancyRequests", "DamageAmount", "TEXT");
        AddColumnIfMissing(connection, "OccupancyRequests", "DecisionNote", "TEXT");
        AddColumnIfMissing(connection, "LedgerLines", "ChargeLineId", "INTEGER");
        AddColumnIfMissing(connection, "PaymentReceipts", "Method", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "PaymentReceipts", "Reference", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "PaymentReceipts", "PaidOn", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "PaymentReceipts", "ReceiptNumber", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "Repairs", "ComplaintId", "INTEGER");
        AddColumnIfMissing(connection, "GuestApprovals", "StayId", "INTEGER NOT NULL DEFAULT 0");
        AddColumnIfMissing(connection, "GuestApprovals", "TenantUserId", "INTEGER NOT NULL DEFAULT 0");
        AddColumnIfMissing(connection, "GuestApprovals", "Phone", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "Complaints", "LinkedComplaintId", "INTEGER");
        AddColumnIfMissing(connection, "GateEntries", "Direction", "TEXT NOT NULL DEFAULT 'IN'");
        AddColumnIfMissing(connection, "TenantApplications", "NeededUntil", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "TenantApplications", "RequestedMoveIn", "TEXT NOT NULL DEFAULT ''");
        Execute(connection, DatabaseTableSql.LinkRepairsToComplaints);
        Execute(connection, """
            CREATE UNIQUE INDEX IF NOT EXISTS IX_Ledger_ChargeStayPeriod
                ON LedgerLines(StayId, Period) WHERE Type = 'CHARGE' AND Period IS NOT NULL;
            CREATE UNIQUE INDEX IF NOT EXISTS IX_Ledger_LateFeeCharge
                ON LedgerLines(ChargeLineId) WHERE Type = 'LATE_FEE' AND ChargeLineId IS NOT NULL;
            """);
    }

    private static void UpgradeEmailLogTable(SqliteConnection connection)
    {
        if (!HasTable(connection, "EmailLog"))
        {
            return;
        }

        AddColumnIfMissing(connection, "EmailLog", "Body", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "EmailLog", "RecipientRole", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "EmailLog", "RecipientEmail", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "EmailLog", "Subject", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "EmailLog", "RelatedId", "INTEGER");
        AddColumnIfMissing(connection, "EmailLog", "SentAt", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "EmailLog", "Result", "TEXT NOT NULL DEFAULT ''");
    }

    private static void UpgradeTenantApplicationsTable(SqliteConnection connection)
    {
        if (!HasTable(connection, "TenantApplications"))
        {
            return;
        }

        AddColumnIfMissing(connection, "TenantApplications", "RequestedMoveIn", "TEXT NOT NULL DEFAULT ''");
        AddColumnIfMissing(connection, "TenantApplications", "NeededUntil", "TEXT NOT NULL DEFAULT ''");
    }

    private static void MigrateUsersRoleToRoleId(SqliteConnection connection)
    {
        if (!HasTable(connection, "Users") || !HasColumn(connection, "Users", "Role"))
        {
            return;
        }

        AddColumnIfMissing(connection, "Users", "RoleId", "INTEGER NOT NULL DEFAULT 3");
        Execute(connection, """
            UPDATE Users
            SET RoleId = CASE UPPER(Role)
                WHEN 'OWNER' THEN 1
                WHEN 'MANAGER' THEN 2
                WHEN 'TENANT' THEN 3
                WHEN 'GUARD' THEN 4
                ELSE 3
            END
            """);
        Execute(connection, """
            CREATE TABLE Users_new (
                Id INTEGER PRIMARY KEY,
                FirstName TEXT NOT NULL,
                LastName TEXT NOT NULL,
                Email TEXT NOT NULL UNIQUE,
                Phone TEXT NOT NULL,
                PasswordHash TEXT NOT NULL,
                RoleId INTEGER NOT NULL,
                Verified INTEGER NOT NULL,
                VerificationToken TEXT,
                VerificationExpiry TEXT,
                CreatedAt TEXT NOT NULL,
                ModifiedAt TEXT NOT NULL,
                CreatedBy INTEGER NOT NULL,
                ModifiedBy INTEGER NOT NULL
            );
            INSERT INTO Users_new (
                Id, FirstName, LastName, Email, Phone, PasswordHash, RoleId, Verified,
                VerificationToken, VerificationExpiry, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
            SELECT Id, FirstName, LastName, Email, Phone, PasswordHash, RoleId, Verified,
                VerificationToken, VerificationExpiry, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy
            FROM Users;
            DROP TABLE Users;
            ALTER TABLE Users_new RENAME TO Users;
            """);
    }

    private static void MigrateBuildingStaffRoleToRoleId(SqliteConnection connection)
    {
        if (!HasTable(connection, "BuildingStaff") || !HasColumn(connection, "BuildingStaff", "Role"))
        {
            return;
        }

        AddColumnIfMissing(connection, "BuildingStaff", "RoleId", "INTEGER NOT NULL DEFAULT 3");
        Execute(connection, """
            UPDATE BuildingStaff
            SET RoleId = CASE UPPER(Role)
                WHEN 'OWNER' THEN 1
                WHEN 'MANAGER' THEN 2
                WHEN 'TENANT' THEN 3
                WHEN 'GUARD' THEN 4
                ELSE 3
            END
            """);
        Execute(connection, """
            CREATE TABLE BuildingStaff_new (
                BuildingId INTEGER NOT NULL,
                UserId INTEGER NOT NULL,
                RoleId INTEGER NOT NULL,
                CreatedAt TEXT NOT NULL,
                ModifiedAt TEXT NOT NULL,
                CreatedBy INTEGER NOT NULL,
                ModifiedBy INTEGER NOT NULL,
                PRIMARY KEY (BuildingId, UserId)
            );
            INSERT INTO BuildingStaff_new (
                BuildingId, UserId, RoleId, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
            SELECT BuildingId, UserId, RoleId, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy
            FROM BuildingStaff;
            DROP TABLE BuildingStaff;
            ALTER TABLE BuildingStaff_new RENAME TO BuildingStaff;
            """);
    }

    private static void MigrateActorColumnsToEmail(SqliteConnection connection)
    {
        foreach (var table in AuditTables)
        {
            if (!HasTable(connection, table) || !HasColumn(connection, table, "CreatedBy"))
            {
                continue;
            }

            ConvertActorColumn(connection, table, "CreatedBy");
            ConvertActorColumn(connection, table, "ModifiedBy");
        }

        RecreateTableIfActorIsInteger(connection, "Users");
        RecreateTableIfActorIsInteger(connection, "Roles");
        RecreateTableIfActorIsInteger(connection, "EmailLog");
        RecreateTableIfActorIsInteger(connection, "BuildingStaff");
        DropEmptyIntegerActorTables(connection);
        Execute(connection, DatabaseSchema.CreateTables);
    }

    private static void DropEmptyIntegerActorTables(SqliteConnection connection)
    {
        foreach (var table in AuditTables)
        {
            if (!HasTable(connection, table) || !IsIntegerColumn(connection, table, "CreatedBy"))
            {
                continue;
            }

            if (CountRows(connection, table) > 0)
            {
                continue;
            }

            Execute(connection, DatabaseTableSql.DropTable(table));
        }
    }

    private static int CountRows(SqliteConnection connection, string table)
    {
        using var command = connection.CreateCommand();
        command.CommandText = DatabaseTableSql.CountRows(table);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static void ConvertActorColumn(SqliteConnection connection, string table, string column)
    {
        Execute(connection, DatabaseTableSql.ConvertActorColumn(table, column));
    }

    private static void RecreateTableIfActorIsInteger(SqliteConnection connection, string table)
    {
        if (!HasTable(connection, table) || !IsIntegerColumn(connection, table, "CreatedBy"))
        {
            return;
        }

        if (table == "Users")
        {
            Execute(connection, """
                CREATE TABLE Users_new (
                    Id INTEGER PRIMARY KEY,
                    FirstName TEXT NOT NULL,
                    LastName TEXT NOT NULL,
                    Email TEXT NOT NULL UNIQUE,
                    Phone TEXT NOT NULL,
                    PasswordHash TEXT NOT NULL,
                    RoleId INTEGER NOT NULL,
                    Verified INTEGER NOT NULL,
                    VerificationToken TEXT,
                    VerificationExpiry TEXT,
                    CreatedAt TEXT NOT NULL,
                    ModifiedAt TEXT NOT NULL,
                    CreatedBy TEXT NOT NULL,
                    ModifiedBy TEXT NOT NULL
                );
                INSERT INTO Users_new (
                    Id, FirstName, LastName, Email, Phone, PasswordHash, RoleId, Verified,
                    VerificationToken, VerificationExpiry, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
                SELECT Id, FirstName, LastName, Email, Phone, PasswordHash, RoleId, Verified,
                    VerificationToken, VerificationExpiry, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy
                FROM Users;
                DROP TABLE Users;
                ALTER TABLE Users_new RENAME TO Users;
                """);
            return;
        }

        if (table == "Roles")
        {
            Execute(connection, """
                CREATE TABLE Roles_new (
                    Id INTEGER PRIMARY KEY,
                    Name TEXT NOT NULL UNIQUE,
                    CreatedAt TEXT NOT NULL,
                    ModifiedAt TEXT NOT NULL,
                    CreatedBy TEXT NOT NULL,
                    ModifiedBy TEXT NOT NULL
                );
                INSERT INTO Roles_new (Id, Name, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
                SELECT Id, Name, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy FROM Roles;
                DROP TABLE Roles;
                ALTER TABLE Roles_new RENAME TO Roles;
                """);
            return;
        }

        if (table == "EmailLog")
        {
            Execute(connection, """
                CREATE TABLE EmailLog_new (
                    Id INTEGER PRIMARY KEY,
                    RecipientRole TEXT NOT NULL,
                    RecipientEmail TEXT NOT NULL,
                    Subject TEXT NOT NULL,
                    Body TEXT NOT NULL,
                    RelatedId INTEGER,
                    SentAt TEXT NOT NULL,
                    Result TEXT NOT NULL,
                    CreatedAt TEXT NOT NULL,
                    ModifiedAt TEXT NOT NULL,
                    CreatedBy TEXT NOT NULL,
                    ModifiedBy TEXT NOT NULL
                );
                INSERT INTO EmailLog_new (
                    Id, RecipientRole, RecipientEmail, Subject, Body, RelatedId, SentAt, Result,
                    CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
                SELECT Id, RecipientRole, RecipientEmail, Subject, Body, RelatedId, SentAt, Result,
                    CreatedAt, ModifiedAt, CreatedBy, ModifiedBy
                FROM EmailLog;
                DROP TABLE EmailLog;
                ALTER TABLE EmailLog_new RENAME TO EmailLog;
                """);
            return;
        }

        Execute(connection, """
            CREATE TABLE BuildingStaff_new (
                BuildingId INTEGER NOT NULL,
                UserId INTEGER NOT NULL,
                RoleId INTEGER NOT NULL,
                CreatedAt TEXT NOT NULL,
                ModifiedAt TEXT NOT NULL,
                CreatedBy TEXT NOT NULL,
                ModifiedBy TEXT NOT NULL,
                PRIMARY KEY (BuildingId, UserId)
            );
            INSERT INTO BuildingStaff_new (
                BuildingId, UserId, RoleId, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
            SELECT BuildingId, UserId, RoleId, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy
            FROM BuildingStaff;
            DROP TABLE BuildingStaff;
            ALTER TABLE BuildingStaff_new RENAME TO BuildingStaff;
            """);
    }

    private static bool IsIntegerColumn(SqliteConnection connection, string table, string column)
    {
        using var command = connection.CreateCommand();
        command.CommandText = DatabaseTableSql.TableInfo(table);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            if (string.Equals(reader.GetString(1), column, StringComparison.OrdinalIgnoreCase))
            {
                return string.Equals(reader.GetString(2), "INTEGER", StringComparison.OrdinalIgnoreCase);
            }
        }

        return false;
    }

    private static void AddAuditColumns(SqliteConnection connection)
    {
        foreach (var table in AuditTables)
        {
            if (!HasTable(connection, table))
            {
                continue;
            }

            AddColumnIfMissing(connection, table, "CreatedAt", "TEXT NOT NULL DEFAULT ''");
            AddColumnIfMissing(connection, table, "ModifiedAt", "TEXT NOT NULL DEFAULT ''");
            AddColumnIfMissing(connection, table, "CreatedBy", "TEXT NOT NULL DEFAULT ''");
            AddColumnIfMissing(connection, table, "ModifiedBy", "TEXT NOT NULL DEFAULT ''");
        }
    }

    private static void AddColumnIfMissing(SqliteConnection connection, string table, string column, string definition)
    {
        if (HasColumn(connection, table, column))
        {
            return;
        }

        Execute(connection, DatabaseTableSql.AddColumn(table, column, definition));
    }

    private static bool HasTable(SqliteConnection connection, string table)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT 1 FROM sqlite_master WHERE type = 'table' AND name = $name";
        command.Parameters.AddWithValue("$name", table);
        return command.ExecuteScalar() != null;
    }

    private static bool HasColumn(SqliteConnection connection, string table, string column)
    {
        using var command = connection.CreateCommand();
        command.CommandText = DatabaseTableSql.TableInfo(table);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            if (string.Equals(reader.GetString(1), column, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static void Execute(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
