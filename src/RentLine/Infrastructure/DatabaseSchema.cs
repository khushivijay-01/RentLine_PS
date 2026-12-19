namespace RentLine.Infrastructure;

public static class DatabaseSchema
{
    public const string CreateTables = """
        CREATE TABLE IF NOT EXISTS Users (
            Id INTEGER PRIMARY KEY,
            Name TEXT NOT NULL,
            Email TEXT NOT NULL UNIQUE,
            PasswordHash TEXT NOT NULL,
            Role TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS Buildings (
            Id INTEGER PRIMARY KEY,
            Name TEXT NOT NULL,
            TimeZone TEXT NOT NULL,
            DueDay INTEGER NOT NULL,
            GraceDays INTEGER NOT NULL,
            FeeType TEXT NOT NULL,
            FeeAmount TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS BuildingStaff (
            BuildingId INTEGER NOT NULL,
            UserId INTEGER NOT NULL,
            Role TEXT NOT NULL,
            PRIMARY KEY (BuildingId, UserId)
        );
        CREATE TABLE IF NOT EXISTS Flats (
            Id INTEGER PRIMARY KEY,
            BuildingId INTEGER NOT NULL,
            Number TEXT NOT NULL,
            MonthlyRent TEXT NOT NULL,
            UNIQUE (BuildingId, Number)
        );
        CREATE TABLE IF NOT EXISTS Stays (
            Id INTEGER PRIMARY KEY,
            FlatId INTEGER NOT NULL,
            TenantUserId INTEGER NOT NULL,
            MoveIn TEXT NOT NULL,
            MoveOut TEXT,
            IsCurrent INTEGER NOT NULL
        );
        CREATE TABLE IF NOT EXISTS LedgerLines (
            Id INTEGER PRIMARY KEY,
            StayId INTEGER NOT NULL,
            Type TEXT NOT NULL,
            Amount TEXT NOT NULL,
            Period TEXT,
            Reason TEXT,
            PostedByUserId INTEGER NOT NULL,
            PostedAt TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS PaymentReceipts (
            Id INTEGER PRIMARY KEY,
            StayId INTEGER NOT NULL,
            Amount TEXT NOT NULL,
            IdempotencyKey TEXT NOT NULL UNIQUE
        );
        CREATE TABLE IF NOT EXISTS Repairs (
            Id INTEGER PRIMARY KEY,
            StayId INTEGER NOT NULL,
            FlatId INTEGER NOT NULL,
            Category TEXT NOT NULL,
            Priority TEXT,
            Status TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS RepairAssignments (
            Id INTEGER PRIMARY KEY,
            RepairId INTEGER NOT NULL,
            WorkerName TEXT NOT NULL,
            Phone TEXT NOT NULL,
            FlatNumber TEXT NOT NULL,
            ScheduledAt TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS GuestApprovals (
            Id INTEGER PRIMARY KEY,
            FlatId INTEGER NOT NULL,
            GuestName TEXT NOT NULL,
            Date TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS Complaints (
            Id INTEGER PRIMARY KEY,
            StayId INTEGER NOT NULL,
            FlatId INTEGER NOT NULL,
            Category TEXT NOT NULL,
            Description TEXT NOT NULL,
            Status TEXT NOT NULL,
            SubmittedAt TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS GateEntries (
            Id INTEGER PRIMARY KEY,
            BuildingId INTEGER NOT NULL,
            FlatId INTEGER NOT NULL,
            PersonName TEXT NOT NULL,
            Kind TEXT NOT NULL,
            EnteredAt TEXT NOT NULL,
            GuardUserId INTEGER NOT NULL
        );
        CREATE TABLE IF NOT EXISTS EmailLog (
            Id INTEGER PRIMARY KEY,
            RecipientRole TEXT NOT NULL,
            RecipientEmail TEXT NOT NULL,
            Subject TEXT NOT NULL,
            RelatedId INTEGER,
            SentAt TEXT NOT NULL,
            Result TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS AuditLogs (
            Id INTEGER PRIMARY KEY,
            UserId INTEGER NOT NULL,
            Action TEXT NOT NULL,
            RecordId INTEGER,
            At TEXT NOT NULL
        );
        """;
}
