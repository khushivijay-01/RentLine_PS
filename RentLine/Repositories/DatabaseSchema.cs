namespace RentLine.Repositories;

public static class DatabaseSchema
{
    public const int Version = 1;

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
            PRIMARY KEY (BuildingId, UserId),
            FOREIGN KEY (BuildingId) REFERENCES Buildings(Id),
            FOREIGN KEY (UserId) REFERENCES Users(Id)
        );
        CREATE TABLE IF NOT EXISTS Flats (
            Id INTEGER PRIMARY KEY,
            BuildingId INTEGER NOT NULL,
            Number TEXT NOT NULL,
            MonthlyRent TEXT NOT NULL,
            UNIQUE (BuildingId, Number),
            FOREIGN KEY (BuildingId) REFERENCES Buildings(Id)
        );
        CREATE TABLE IF NOT EXISTS Stays (
            Id INTEGER PRIMARY KEY,
            FlatId INTEGER NOT NULL,
            TenantUserId INTEGER NOT NULL,
            MoveIn TEXT NOT NULL,
            MoveOut TEXT,
            IsCurrent INTEGER NOT NULL,
            FOREIGN KEY (FlatId) REFERENCES Flats(Id),
            FOREIGN KEY (TenantUserId) REFERENCES Users(Id)
        );
        CREATE UNIQUE INDEX IF NOT EXISTS UX_Stays_OneCurrentPerFlat
            ON Stays (FlatId)
            WHERE IsCurrent = 1;
        CREATE TABLE IF NOT EXISTS LedgerLines (
            Id INTEGER PRIMARY KEY,
            StayId INTEGER NOT NULL,
            Type TEXT NOT NULL,
            Amount TEXT NOT NULL,
            Period TEXT,
            Reason TEXT,
            ChargeId INTEGER,
            PostedByUserId INTEGER NOT NULL,
            PostedAt TEXT NOT NULL,
            FOREIGN KEY (StayId) REFERENCES Stays(Id),
            FOREIGN KEY (ChargeId) REFERENCES LedgerLines(Id),
            FOREIGN KEY (PostedByUserId) REFERENCES Users(Id)
        );
        CREATE UNIQUE INDEX IF NOT EXISTS UX_LedgerLines_OneChargePerStayPeriod
            ON LedgerLines (StayId, Period)
            WHERE Type = 'CHARGE';
        CREATE UNIQUE INDEX IF NOT EXISTS UX_LedgerLines_OneLateFeePerCharge
            ON LedgerLines (ChargeId)
            WHERE Type = 'LATE_FEE';
        CREATE TRIGGER IF NOT EXISTS TR_LedgerLines_NoUpdate
        BEFORE UPDATE ON LedgerLines
        BEGIN
            SELECT RAISE(ABORT, 'Ledger lines are insert-only.');
        END;
        CREATE TRIGGER IF NOT EXISTS TR_LedgerLines_NoDelete
        BEFORE DELETE ON LedgerLines
        BEGIN
            SELECT RAISE(ABORT, 'Ledger lines are insert-only.');
        END;
        CREATE TABLE IF NOT EXISTS PaymentReceipts (
            Id INTEGER PRIMARY KEY,
            StayId INTEGER NOT NULL,
            Amount TEXT NOT NULL,
            PaymentDate TEXT NOT NULL,
            Method TEXT NOT NULL,
            Reference TEXT NOT NULL,
            IdempotencyKey TEXT NOT NULL UNIQUE,
            FOREIGN KEY (StayId) REFERENCES Stays(Id)
        );
        CREATE TABLE IF NOT EXISTS Repairs (
            Id INTEGER PRIMARY KEY,
            StayId INTEGER NOT NULL,
            FlatId INTEGER NOT NULL,
            Category TEXT NOT NULL,
            Priority TEXT,
            Status TEXT NOT NULL,
            FOREIGN KEY (StayId) REFERENCES Stays(Id),
            FOREIGN KEY (FlatId) REFERENCES Flats(Id)
        );
        CREATE TABLE IF NOT EXISTS RepairAssignments (
            Id INTEGER PRIMARY KEY,
            RepairId INTEGER NOT NULL,
            WorkerName TEXT NOT NULL,
            Phone TEXT NOT NULL,
            FlatNumber TEXT NOT NULL,
            ScheduledAt TEXT NOT NULL,
            FOREIGN KEY (RepairId) REFERENCES Repairs(Id)
        );
        CREATE TABLE IF NOT EXISTS GuestApprovals (
            Id INTEGER PRIMARY KEY,
            FlatId INTEGER NOT NULL,
            GuestName TEXT NOT NULL,
            Date TEXT NOT NULL,
            FOREIGN KEY (FlatId) REFERENCES Flats(Id)
        );
        CREATE TABLE IF NOT EXISTS Complaints (
            Id INTEGER PRIMARY KEY,
            StayId INTEGER NOT NULL,
            FlatId INTEGER NOT NULL,
            Category TEXT NOT NULL,
            Description TEXT NOT NULL,
            Status TEXT NOT NULL,
            SubmittedAt TEXT NOT NULL,
            FOREIGN KEY (StayId) REFERENCES Stays(Id),
            FOREIGN KEY (FlatId) REFERENCES Flats(Id)
        );
        CREATE TABLE IF NOT EXISTS GateEntries (
            Id INTEGER PRIMARY KEY,
            BuildingId INTEGER NOT NULL,
            FlatId INTEGER NOT NULL,
            PersonName TEXT NOT NULL,
            Kind TEXT NOT NULL,
            EnteredAt TEXT NOT NULL,
            GuardUserId INTEGER NOT NULL,
            FOREIGN KEY (BuildingId) REFERENCES Buildings(Id),
            FOREIGN KEY (FlatId) REFERENCES Flats(Id),
            FOREIGN KEY (GuardUserId) REFERENCES Users(Id)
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
            At TEXT NOT NULL,
            FOREIGN KEY (UserId) REFERENCES Users(Id)
        );
        """;
}
