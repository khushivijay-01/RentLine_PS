namespace RentLine.Repositories;

public static class DatabaseSchema
{
    public const int Version = 1;

    public const string CreateTables = """
        CREATE TABLE IF NOT EXISTS Roles (
            Id INTEGER PRIMARY KEY,
            Name TEXT NOT NULL UNIQUE,
            CreatedAt TEXT NOT NULL,
            ModifiedAt TEXT NOT NULL,
            CreatedBy TEXT NOT NULL,
            ModifiedBy TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS Users (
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
            RefreshToken TEXT,
            RefreshTokenExpiry TEXT,
            ResetToken TEXT,
            ResetExpiry TEXT,
            CreatedAt TEXT NOT NULL,
            ModifiedAt TEXT NOT NULL,
            CreatedBy TEXT NOT NULL,
            ModifiedBy TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS Buildings (
            Id INTEGER PRIMARY KEY,
            Name TEXT NOT NULL,
            TimeZone TEXT NOT NULL,
            DueDay INTEGER NOT NULL,
            GraceDays INTEGER NOT NULL,
            FeeType TEXT NOT NULL,
            FeeAmount TEXT NOT NULL,
            CreatedAt TEXT NOT NULL,
            ModifiedAt TEXT NOT NULL,
            CreatedBy TEXT NOT NULL,
            ModifiedBy TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS BuildingStaff (
            BuildingId INTEGER NOT NULL,
            UserId INTEGER NOT NULL,
            RoleId INTEGER NOT NULL,
            CreatedAt TEXT NOT NULL,
            ModifiedAt TEXT NOT NULL,
            CreatedBy TEXT NOT NULL,
            ModifiedBy TEXT NOT NULL,
            PRIMARY KEY (BuildingId, UserId)
        );
        CREATE TABLE IF NOT EXISTS Flats (
            Id INTEGER PRIMARY KEY,
            BuildingId INTEGER NOT NULL,
            Floor TEXT NOT NULL,
            Number TEXT NOT NULL,
            MonthlyRent TEXT NOT NULL,
            Furnishing TEXT NOT NULL DEFAULT 'UNFURNISHED',
            Description TEXT NOT NULL DEFAULT '',
            CreatedAt TEXT NOT NULL,
            ModifiedAt TEXT NOT NULL,
            CreatedBy TEXT NOT NULL,
            ModifiedBy TEXT NOT NULL,
            UNIQUE (BuildingId, Number)
        );
        CREATE TABLE IF NOT EXISTS Stays (
            Id INTEGER PRIMARY KEY,
            FlatId INTEGER NOT NULL,
            TenantUserId INTEGER NOT NULL,
            MoveIn TEXT NOT NULL,
            MoveOut TEXT,
            IsCurrent INTEGER NOT NULL,
            CreatedAt TEXT NOT NULL,
            ModifiedAt TEXT NOT NULL,
            CreatedBy TEXT NOT NULL,
            ModifiedBy TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS OccupancyRequests (
            Id INTEGER PRIMARY KEY,
            FlatId INTEGER NOT NULL,
            TenantUserId INTEGER,
            RequestedByUserId INTEGER NOT NULL,
            Kind TEXT NOT NULL,
            Status TEXT NOT NULL,
            MoveDate TEXT,
            DamageAmount TEXT,
            DecisionNote TEXT,
            CreatedAt TEXT NOT NULL,
            ModifiedAt TEXT NOT NULL,
            CreatedBy TEXT NOT NULL,
            ModifiedBy TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS TenantApplications (
            RequestId INTEGER PRIMARY KEY,
            DateOfBirth TEXT NOT NULL,
            Address TEXT NOT NULL,
            EmergencyContactName TEXT NOT NULL,
            EmergencyContactPhone TEXT NOT NULL,
            OccupantsJson TEXT NOT NULL,
            Occupation TEXT NOT NULL,
            RequestedMoveIn TEXT NOT NULL DEFAULT '',
            NeededUntil TEXT NOT NULL DEFAULT '',
            IdentityStatus TEXT NOT NULL,
            IdentityCheckedAt TEXT,
            IdentityCheckedBy TEXT,
            IdentityNote TEXT,
            DecisionNote TEXT,
            CreatedAt TEXT NOT NULL,
            ModifiedAt TEXT NOT NULL,
            CreatedBy TEXT NOT NULL,
            ModifiedBy TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS LedgerLines (
            Id INTEGER PRIMARY KEY,
            StayId INTEGER NOT NULL,
            Type TEXT NOT NULL,
            Amount TEXT NOT NULL,
            Period TEXT,
            Reason TEXT,
            ChargeLineId INTEGER,
            PostedByUserId INTEGER NOT NULL,
            PostedAt TEXT NOT NULL,
            CreatedAt TEXT NOT NULL,
            ModifiedAt TEXT NOT NULL,
            CreatedBy TEXT NOT NULL,
            ModifiedBy TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS PaymentReceipts (
            Id INTEGER PRIMARY KEY,
            StayId INTEGER NOT NULL,
            Amount TEXT NOT NULL,
            IdempotencyKey TEXT NOT NULL UNIQUE,
            Method TEXT NOT NULL DEFAULT '',
            Reference TEXT NOT NULL DEFAULT '',
            PaidOn TEXT NOT NULL DEFAULT '',
            ReceiptNumber TEXT NOT NULL DEFAULT '',
            CreatedAt TEXT NOT NULL,
            ModifiedAt TEXT NOT NULL,
            CreatedBy TEXT NOT NULL,
            ModifiedBy TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS Repairs (
            Id INTEGER PRIMARY KEY,
            StayId INTEGER NOT NULL,
            FlatId INTEGER NOT NULL,
            ComplaintId INTEGER,
            Category TEXT NOT NULL,
            Priority TEXT,
            Status TEXT NOT NULL,
            CreatedAt TEXT NOT NULL,
            ModifiedAt TEXT NOT NULL,
            CreatedBy TEXT NOT NULL,
            ModifiedBy TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS RepairAssignments (
            Id INTEGER PRIMARY KEY,
            RepairId INTEGER NOT NULL,
            WorkerName TEXT NOT NULL,
            Phone TEXT NOT NULL,
            FlatNumber TEXT NOT NULL,
            ScheduledAt TEXT NOT NULL,
            CreatedAt TEXT NOT NULL,
            ModifiedAt TEXT NOT NULL,
            CreatedBy TEXT NOT NULL,
            ModifiedBy TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS GuestApprovals (
            Id INTEGER PRIMARY KEY,
            FlatId INTEGER NOT NULL,
            StayId INTEGER NOT NULL DEFAULT 0,
            TenantUserId INTEGER NOT NULL DEFAULT 0,
            GuestName TEXT NOT NULL,
            Phone TEXT NOT NULL DEFAULT '',
            Date TEXT NOT NULL,
            CreatedAt TEXT NOT NULL,
            ModifiedAt TEXT NOT NULL,
            CreatedBy TEXT NOT NULL,
            ModifiedBy TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS Complaints (
            Id INTEGER PRIMARY KEY,
            StayId INTEGER NOT NULL,
            FlatId INTEGER NOT NULL,
            Category TEXT NOT NULL,
            Description TEXT NOT NULL,
            Status TEXT NOT NULL,
            LinkedComplaintId INTEGER,
            SubmittedAt TEXT NOT NULL,
            CreatedAt TEXT NOT NULL,
            ModifiedAt TEXT NOT NULL,
            CreatedBy TEXT NOT NULL,
            ModifiedBy TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS VisitorLogs (
            Id INTEGER PRIMARY KEY,
            BuildingId INTEGER NOT NULL,
            PersonName TEXT NOT NULL,
            Phone TEXT NOT NULL,
            CheckedInAt TEXT NOT NULL,
            CheckedOutAt TEXT,
            GuardUserId INTEGER NOT NULL,
            CreatedAt TEXT NOT NULL,
            ModifiedAt TEXT NOT NULL,
            CreatedBy TEXT NOT NULL,
            ModifiedBy TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS GateEntries (
            Id INTEGER PRIMARY KEY,
            BuildingId INTEGER NOT NULL,
            FlatId INTEGER NOT NULL,
            PersonName TEXT NOT NULL,
            Kind TEXT NOT NULL,
            Direction TEXT NOT NULL DEFAULT 'IN',
            EnteredAt TEXT NOT NULL,
            GuardUserId INTEGER NOT NULL,
            CreatedAt TEXT NOT NULL,
            ModifiedAt TEXT NOT NULL,
            CreatedBy TEXT NOT NULL,
            ModifiedBy TEXT NOT NULL
        );
        CREATE TABLE IF NOT EXISTS EmailLog (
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
        CREATE TABLE IF NOT EXISTS AuditLogs (
            Id INTEGER PRIMARY KEY,
            UserId INTEGER NOT NULL,
            Action TEXT NOT NULL,
            RecordId INTEGER,
            At TEXT NOT NULL,
            CreatedAt TEXT NOT NULL,
            ModifiedAt TEXT NOT NULL,
            CreatedBy TEXT NOT NULL,
            ModifiedBy TEXT NOT NULL
        );
        CREATE UNIQUE INDEX IF NOT EXISTS IX_Stays_CurrentFlat
            ON Stays(FlatId) WHERE IsCurrent = 1;
        CREATE UNIQUE INDEX IF NOT EXISTS IX_Stays_CurrentTenant
            ON Stays(TenantUserId) WHERE IsCurrent = 1;
        """;
}
