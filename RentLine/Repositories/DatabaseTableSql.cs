namespace RentLine.Repositories;

internal static class DatabaseTableSql
{
    public const string LinkRepairsToComplaints = """
        UPDATE Repairs
        SET ComplaintId = (
            SELECT c.Id
            FROM Complaints c
            WHERE c.StayId = Repairs.StayId
              AND c.FlatId = Repairs.FlatId
              AND c.Category = Repairs.Category
              AND c.LinkedComplaintId IS NULL
              AND c.SubmittedAt <= Repairs.CreatedAt
            ORDER BY c.SubmittedAt DESC, c.Id DESC
            LIMIT 1
        )
        WHERE ComplaintId IS NULL
        """;

    public static string DropTable(string table) => table switch
    {
        "Roles" => "DROP TABLE Roles",
        "Users" => "DROP TABLE Users",
        "Buildings" => "DROP TABLE Buildings",
        "BuildingStaff" => "DROP TABLE BuildingStaff",
        "Flats" => "DROP TABLE Flats",
        "Stays" => "DROP TABLE Stays",
        "OccupancyRequests" => "DROP TABLE OccupancyRequests",
        "TenantApplications" => "DROP TABLE TenantApplications",
        "LedgerLines" => "DROP TABLE LedgerLines",
        "PaymentReceipts" => "DROP TABLE PaymentReceipts",
        "Repairs" => "DROP TABLE Repairs",
        "RepairAssignments" => "DROP TABLE RepairAssignments",
        "GuestApprovals" => "DROP TABLE GuestApprovals",
        "Complaints" => "DROP TABLE Complaints",
        "GateEntries" => "DROP TABLE GateEntries",
        "VisitorLogs" => "DROP TABLE VisitorLogs",
        "EmailLog" => "DROP TABLE EmailLog",
        "AuditLogs" => "DROP TABLE AuditLogs",
        _ => throw new ArgumentOutOfRangeException(nameof(table))
    };

    public static string CountRows(string table) => table switch
    {
        "Roles" => "SELECT COUNT(*) FROM Roles",
        "Users" => "SELECT COUNT(*) FROM Users",
        "Buildings" => "SELECT COUNT(*) FROM Buildings",
        "BuildingStaff" => "SELECT COUNT(*) FROM BuildingStaff",
        "Flats" => "SELECT COUNT(*) FROM Flats",
        "Stays" => "SELECT COUNT(*) FROM Stays",
        "OccupancyRequests" => "SELECT COUNT(*) FROM OccupancyRequests",
        "TenantApplications" => "SELECT COUNT(*) FROM TenantApplications",
        "LedgerLines" => "SELECT COUNT(*) FROM LedgerLines",
        "PaymentReceipts" => "SELECT COUNT(*) FROM PaymentReceipts",
        "Repairs" => "SELECT COUNT(*) FROM Repairs",
        "RepairAssignments" => "SELECT COUNT(*) FROM RepairAssignments",
        "GuestApprovals" => "SELECT COUNT(*) FROM GuestApprovals",
        "Complaints" => "SELECT COUNT(*) FROM Complaints",
        "GateEntries" => "SELECT COUNT(*) FROM GateEntries",
        "VisitorLogs" => "SELECT COUNT(*) FROM VisitorLogs",
        "EmailLog" => "SELECT COUNT(*) FROM EmailLog",
        "AuditLogs" => "SELECT COUNT(*) FROM AuditLogs",
        _ => throw new ArgumentOutOfRangeException(nameof(table))
    };

    public static string TableInfo(string table) => table switch
    {
        "Roles" => "PRAGMA table_info(Roles)",
        "Users" => "PRAGMA table_info(Users)",
        "Buildings" => "PRAGMA table_info(Buildings)",
        "BuildingStaff" => "PRAGMA table_info(BuildingStaff)",
        "Flats" => "PRAGMA table_info(Flats)",
        "Stays" => "PRAGMA table_info(Stays)",
        "OccupancyRequests" => "PRAGMA table_info(OccupancyRequests)",
        "TenantApplications" => "PRAGMA table_info(TenantApplications)",
        "LedgerLines" => "PRAGMA table_info(LedgerLines)",
        "PaymentReceipts" => "PRAGMA table_info(PaymentReceipts)",
        "Repairs" => "PRAGMA table_info(Repairs)",
        "RepairAssignments" => "PRAGMA table_info(RepairAssignments)",
        "GuestApprovals" => "PRAGMA table_info(GuestApprovals)",
        "Complaints" => "PRAGMA table_info(Complaints)",
        "GateEntries" => "PRAGMA table_info(GateEntries)",
        "VisitorLogs" => "PRAGMA table_info(VisitorLogs)",
        "EmailLog" => "PRAGMA table_info(EmailLog)",
        "AuditLogs" => "PRAGMA table_info(AuditLogs)",
        _ => throw new ArgumentOutOfRangeException(nameof(table))
    };

    public static string AddColumn(string table, string column, string definition)
    {
        return (table, column, definition) switch
        {
            ("Users", "FirstName", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Users ADD COLUMN FirstName TEXT NOT NULL DEFAULT ''",
            ("Users", "LastName", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Users ADD COLUMN LastName TEXT NOT NULL DEFAULT ''",
            ("Users", "Phone", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Users ADD COLUMN Phone TEXT NOT NULL DEFAULT ''",
            ("Users", "Verified", "INTEGER NOT NULL DEFAULT 0") => "ALTER TABLE Users ADD COLUMN Verified INTEGER NOT NULL DEFAULT 0",
            ("Users", "VerificationToken", "TEXT") => "ALTER TABLE Users ADD COLUMN VerificationToken TEXT",
            ("Users", "VerificationExpiry", "TEXT") => "ALTER TABLE Users ADD COLUMN VerificationExpiry TEXT",
            ("Users", "RefreshToken", "TEXT") => "ALTER TABLE Users ADD COLUMN RefreshToken TEXT",
            ("Users", "RefreshTokenExpiry", "TEXT") => "ALTER TABLE Users ADD COLUMN RefreshTokenExpiry TEXT",
            ("Users", "ResetToken", "TEXT") => "ALTER TABLE Users ADD COLUMN ResetToken TEXT",
            ("Users", "ResetExpiry", "TEXT") => "ALTER TABLE Users ADD COLUMN ResetExpiry TEXT",
            ("Users", "RoleId", "INTEGER NOT NULL DEFAULT 3") => "ALTER TABLE Users ADD COLUMN RoleId INTEGER NOT NULL DEFAULT 3",
            ("EmailLog", "Body", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE EmailLog ADD COLUMN Body TEXT NOT NULL DEFAULT ''",
            ("EmailLog", "RecipientRole", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE EmailLog ADD COLUMN RecipientRole TEXT NOT NULL DEFAULT ''",
            ("EmailLog", "RecipientEmail", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE EmailLog ADD COLUMN RecipientEmail TEXT NOT NULL DEFAULT ''",
            ("EmailLog", "Subject", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE EmailLog ADD COLUMN Subject TEXT NOT NULL DEFAULT ''",
            ("EmailLog", "RelatedId", "INTEGER") => "ALTER TABLE EmailLog ADD COLUMN RelatedId INTEGER",
            ("EmailLog", "SentAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE EmailLog ADD COLUMN SentAt TEXT NOT NULL DEFAULT ''",
            ("EmailLog", "Result", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE EmailLog ADD COLUMN Result TEXT NOT NULL DEFAULT ''",
            ("BuildingStaff", "RoleId", "INTEGER NOT NULL DEFAULT 3") => "ALTER TABLE BuildingStaff ADD COLUMN RoleId INTEGER NOT NULL DEFAULT 3",
            ("Flats", "Furnishing", "TEXT NOT NULL DEFAULT 'UNFURNISHED'") => "ALTER TABLE Flats ADD COLUMN Furnishing TEXT NOT NULL DEFAULT 'UNFURNISHED'",
            ("Flats", "Description", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Flats ADD COLUMN Description TEXT NOT NULL DEFAULT ''",
            ("OccupancyRequests", "MoveDate", "TEXT") => "ALTER TABLE OccupancyRequests ADD COLUMN MoveDate TEXT",
            ("OccupancyRequests", "DamageAmount", "TEXT") => "ALTER TABLE OccupancyRequests ADD COLUMN DamageAmount TEXT",
            ("OccupancyRequests", "DecisionNote", "TEXT") => "ALTER TABLE OccupancyRequests ADD COLUMN DecisionNote TEXT",
            ("LedgerLines", "ChargeLineId", "INTEGER") => "ALTER TABLE LedgerLines ADD COLUMN ChargeLineId INTEGER",
            ("PaymentReceipts", "Method", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE PaymentReceipts ADD COLUMN Method TEXT NOT NULL DEFAULT ''",
            ("PaymentReceipts", "Reference", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE PaymentReceipts ADD COLUMN Reference TEXT NOT NULL DEFAULT ''",
            ("PaymentReceipts", "PaidOn", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE PaymentReceipts ADD COLUMN PaidOn TEXT NOT NULL DEFAULT ''",
            ("PaymentReceipts", "ReceiptNumber", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE PaymentReceipts ADD COLUMN ReceiptNumber TEXT NOT NULL DEFAULT ''",
            ("Repairs", "ComplaintId", "INTEGER") => "ALTER TABLE Repairs ADD COLUMN ComplaintId INTEGER",
            ("GuestApprovals", "StayId", "INTEGER NOT NULL DEFAULT 0") => "ALTER TABLE GuestApprovals ADD COLUMN StayId INTEGER NOT NULL DEFAULT 0",
            ("GuestApprovals", "TenantUserId", "INTEGER NOT NULL DEFAULT 0") => "ALTER TABLE GuestApprovals ADD COLUMN TenantUserId INTEGER NOT NULL DEFAULT 0",
            ("GuestApprovals", "Phone", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE GuestApprovals ADD COLUMN Phone TEXT NOT NULL DEFAULT ''",
            ("Complaints", "LinkedComplaintId", "INTEGER") => "ALTER TABLE Complaints ADD COLUMN LinkedComplaintId INTEGER",
            ("GateEntries", "Direction", "TEXT NOT NULL DEFAULT 'IN'") => "ALTER TABLE GateEntries ADD COLUMN Direction TEXT NOT NULL DEFAULT 'IN'",
            ("TenantApplications", "NeededUntil", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE TenantApplications ADD COLUMN NeededUntil TEXT NOT NULL DEFAULT ''",
            ("TenantApplications", "RequestedMoveIn", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE TenantApplications ADD COLUMN RequestedMoveIn TEXT NOT NULL DEFAULT ''",

            ("Roles", "CreatedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Roles ADD COLUMN CreatedAt TEXT NOT NULL DEFAULT ''",
            ("Roles", "ModifiedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Roles ADD COLUMN ModifiedAt TEXT NOT NULL DEFAULT ''",
            ("Roles", "CreatedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Roles ADD COLUMN CreatedBy TEXT NOT NULL DEFAULT ''",
            ("Roles", "ModifiedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Roles ADD COLUMN ModifiedBy TEXT NOT NULL DEFAULT ''",
            ("Users", "CreatedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Users ADD COLUMN CreatedAt TEXT NOT NULL DEFAULT ''",
            ("Users", "ModifiedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Users ADD COLUMN ModifiedAt TEXT NOT NULL DEFAULT ''",
            ("Users", "CreatedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Users ADD COLUMN CreatedBy TEXT NOT NULL DEFAULT ''",
            ("Users", "ModifiedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Users ADD COLUMN ModifiedBy TEXT NOT NULL DEFAULT ''",
            ("Buildings", "CreatedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Buildings ADD COLUMN CreatedAt TEXT NOT NULL DEFAULT ''",
            ("Buildings", "ModifiedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Buildings ADD COLUMN ModifiedAt TEXT NOT NULL DEFAULT ''",
            ("Buildings", "CreatedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Buildings ADD COLUMN CreatedBy TEXT NOT NULL DEFAULT ''",
            ("Buildings", "ModifiedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Buildings ADD COLUMN ModifiedBy TEXT NOT NULL DEFAULT ''",
            ("BuildingStaff", "CreatedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE BuildingStaff ADD COLUMN CreatedAt TEXT NOT NULL DEFAULT ''",
            ("BuildingStaff", "ModifiedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE BuildingStaff ADD COLUMN ModifiedAt TEXT NOT NULL DEFAULT ''",
            ("BuildingStaff", "CreatedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE BuildingStaff ADD COLUMN CreatedBy TEXT NOT NULL DEFAULT ''",
            ("BuildingStaff", "ModifiedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE BuildingStaff ADD COLUMN ModifiedBy TEXT NOT NULL DEFAULT ''",
            ("Flats", "CreatedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Flats ADD COLUMN CreatedAt TEXT NOT NULL DEFAULT ''",
            ("Flats", "ModifiedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Flats ADD COLUMN ModifiedAt TEXT NOT NULL DEFAULT ''",
            ("Flats", "CreatedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Flats ADD COLUMN CreatedBy TEXT NOT NULL DEFAULT ''",
            ("Flats", "ModifiedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Flats ADD COLUMN ModifiedBy TEXT NOT NULL DEFAULT ''",
            ("Stays", "CreatedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Stays ADD COLUMN CreatedAt TEXT NOT NULL DEFAULT ''",
            ("Stays", "ModifiedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Stays ADD COLUMN ModifiedAt TEXT NOT NULL DEFAULT ''",
            ("Stays", "CreatedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Stays ADD COLUMN CreatedBy TEXT NOT NULL DEFAULT ''",
            ("Stays", "ModifiedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Stays ADD COLUMN ModifiedBy TEXT NOT NULL DEFAULT ''",
            ("OccupancyRequests", "CreatedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE OccupancyRequests ADD COLUMN CreatedAt TEXT NOT NULL DEFAULT ''",
            ("OccupancyRequests", "ModifiedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE OccupancyRequests ADD COLUMN ModifiedAt TEXT NOT NULL DEFAULT ''",
            ("OccupancyRequests", "CreatedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE OccupancyRequests ADD COLUMN CreatedBy TEXT NOT NULL DEFAULT ''",
            ("OccupancyRequests", "ModifiedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE OccupancyRequests ADD COLUMN ModifiedBy TEXT NOT NULL DEFAULT ''",
            ("TenantApplications", "RequestedMoveIn", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE TenantApplications ADD COLUMN RequestedMoveIn TEXT NOT NULL DEFAULT ''",
            ("TenantApplications", "NeededUntil", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE TenantApplications ADD COLUMN NeededUntil TEXT NOT NULL DEFAULT ''",
            ("TenantApplications", "CreatedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE TenantApplications ADD COLUMN CreatedAt TEXT NOT NULL DEFAULT ''",
            ("TenantApplications", "ModifiedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE TenantApplications ADD COLUMN ModifiedAt TEXT NOT NULL DEFAULT ''",
            ("TenantApplications", "CreatedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE TenantApplications ADD COLUMN CreatedBy TEXT NOT NULL DEFAULT ''",
            ("TenantApplications", "ModifiedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE TenantApplications ADD COLUMN ModifiedBy TEXT NOT NULL DEFAULT ''",
            ("LedgerLines", "CreatedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE LedgerLines ADD COLUMN CreatedAt TEXT NOT NULL DEFAULT ''",
            ("LedgerLines", "ModifiedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE LedgerLines ADD COLUMN ModifiedAt TEXT NOT NULL DEFAULT ''",
            ("LedgerLines", "CreatedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE LedgerLines ADD COLUMN CreatedBy TEXT NOT NULL DEFAULT ''",
            ("LedgerLines", "ModifiedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE LedgerLines ADD COLUMN ModifiedBy TEXT NOT NULL DEFAULT ''",
            ("PaymentReceipts", "CreatedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE PaymentReceipts ADD COLUMN CreatedAt TEXT NOT NULL DEFAULT ''",
            ("PaymentReceipts", "ModifiedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE PaymentReceipts ADD COLUMN ModifiedAt TEXT NOT NULL DEFAULT ''",
            ("PaymentReceipts", "CreatedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE PaymentReceipts ADD COLUMN CreatedBy TEXT NOT NULL DEFAULT ''",
            ("PaymentReceipts", "ModifiedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE PaymentReceipts ADD COLUMN ModifiedBy TEXT NOT NULL DEFAULT ''",
            ("Repairs", "CreatedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Repairs ADD COLUMN CreatedAt TEXT NOT NULL DEFAULT ''",
            ("Repairs", "ModifiedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Repairs ADD COLUMN ModifiedAt TEXT NOT NULL DEFAULT ''",
            ("Repairs", "CreatedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Repairs ADD COLUMN CreatedBy TEXT NOT NULL DEFAULT ''",
            ("Repairs", "ModifiedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Repairs ADD COLUMN ModifiedBy TEXT NOT NULL DEFAULT ''",
            ("RepairAssignments", "CreatedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE RepairAssignments ADD COLUMN CreatedAt TEXT NOT NULL DEFAULT ''",
            ("RepairAssignments", "ModifiedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE RepairAssignments ADD COLUMN ModifiedAt TEXT NOT NULL DEFAULT ''",
            ("RepairAssignments", "CreatedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE RepairAssignments ADD COLUMN CreatedBy TEXT NOT NULL DEFAULT ''",
            ("RepairAssignments", "ModifiedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE RepairAssignments ADD COLUMN ModifiedBy TEXT NOT NULL DEFAULT ''",
            ("GuestApprovals", "CreatedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE GuestApprovals ADD COLUMN CreatedAt TEXT NOT NULL DEFAULT ''",
            ("GuestApprovals", "ModifiedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE GuestApprovals ADD COLUMN ModifiedAt TEXT NOT NULL DEFAULT ''",
            ("GuestApprovals", "CreatedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE GuestApprovals ADD COLUMN CreatedBy TEXT NOT NULL DEFAULT ''",
            ("GuestApprovals", "ModifiedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE GuestApprovals ADD COLUMN ModifiedBy TEXT NOT NULL DEFAULT ''",
            ("Complaints", "CreatedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Complaints ADD COLUMN CreatedAt TEXT NOT NULL DEFAULT ''",
            ("Complaints", "ModifiedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Complaints ADD COLUMN ModifiedAt TEXT NOT NULL DEFAULT ''",
            ("Complaints", "CreatedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Complaints ADD COLUMN CreatedBy TEXT NOT NULL DEFAULT ''",
            ("Complaints", "ModifiedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE Complaints ADD COLUMN ModifiedBy TEXT NOT NULL DEFAULT ''",
            ("GateEntries", "CreatedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE GateEntries ADD COLUMN CreatedAt TEXT NOT NULL DEFAULT ''",
            ("GateEntries", "ModifiedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE GateEntries ADD COLUMN ModifiedAt TEXT NOT NULL DEFAULT ''",
            ("GateEntries", "CreatedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE GateEntries ADD COLUMN CreatedBy TEXT NOT NULL DEFAULT ''",
            ("GateEntries", "ModifiedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE GateEntries ADD COLUMN ModifiedBy TEXT NOT NULL DEFAULT ''",
            ("VisitorLogs", "CreatedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE VisitorLogs ADD COLUMN CreatedAt TEXT NOT NULL DEFAULT ''",
            ("VisitorLogs", "ModifiedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE VisitorLogs ADD COLUMN ModifiedAt TEXT NOT NULL DEFAULT ''",
            ("VisitorLogs", "CreatedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE VisitorLogs ADD COLUMN CreatedBy TEXT NOT NULL DEFAULT ''",
            ("VisitorLogs", "ModifiedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE VisitorLogs ADD COLUMN ModifiedBy TEXT NOT NULL DEFAULT ''",
            ("EmailLog", "CreatedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE EmailLog ADD COLUMN CreatedAt TEXT NOT NULL DEFAULT ''",
            ("EmailLog", "ModifiedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE EmailLog ADD COLUMN ModifiedAt TEXT NOT NULL DEFAULT ''",
            ("EmailLog", "CreatedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE EmailLog ADD COLUMN CreatedBy TEXT NOT NULL DEFAULT ''",
            ("EmailLog", "ModifiedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE EmailLog ADD COLUMN ModifiedBy TEXT NOT NULL DEFAULT ''",
            ("AuditLogs", "CreatedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE AuditLogs ADD COLUMN CreatedAt TEXT NOT NULL DEFAULT ''",
            ("AuditLogs", "ModifiedAt", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE AuditLogs ADD COLUMN ModifiedAt TEXT NOT NULL DEFAULT ''",
            ("AuditLogs", "CreatedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE AuditLogs ADD COLUMN CreatedBy TEXT NOT NULL DEFAULT ''",
            ("AuditLogs", "ModifiedBy", "TEXT NOT NULL DEFAULT ''") => "ALTER TABLE AuditLogs ADD COLUMN ModifiedBy TEXT NOT NULL DEFAULT ''",
            _ => throw new ArgumentOutOfRangeException(nameof(table))
        };
    }

    public static string ConvertActorColumn(string table, string column)
    {
        return (table, column) switch
        {
            ("Roles", "CreatedBy") => ConvertSql("Roles", "CreatedBy"),
            ("Roles", "ModifiedBy") => ConvertSql("Roles", "ModifiedBy"),
            ("Users", "CreatedBy") => ConvertSql("Users", "CreatedBy"),
            ("Users", "ModifiedBy") => ConvertSql("Users", "ModifiedBy"),
            ("Buildings", "CreatedBy") => ConvertSql("Buildings", "CreatedBy"),
            ("Buildings", "ModifiedBy") => ConvertSql("Buildings", "ModifiedBy"),
            ("BuildingStaff", "CreatedBy") => ConvertSql("BuildingStaff", "CreatedBy"),
            ("BuildingStaff", "ModifiedBy") => ConvertSql("BuildingStaff", "ModifiedBy"),
            ("Flats", "CreatedBy") => ConvertSql("Flats", "CreatedBy"),
            ("Flats", "ModifiedBy") => ConvertSql("Flats", "ModifiedBy"),
            ("Stays", "CreatedBy") => ConvertSql("Stays", "CreatedBy"),
            ("Stays", "ModifiedBy") => ConvertSql("Stays", "ModifiedBy"),
            ("OccupancyRequests", "CreatedBy") => ConvertSql("OccupancyRequests", "CreatedBy"),
            ("OccupancyRequests", "ModifiedBy") => ConvertSql("OccupancyRequests", "ModifiedBy"),
            ("TenantApplications", "CreatedBy") => ConvertSql("TenantApplications", "CreatedBy"),
            ("TenantApplications", "ModifiedBy") => ConvertSql("TenantApplications", "ModifiedBy"),
            ("LedgerLines", "CreatedBy") => ConvertSql("LedgerLines", "CreatedBy"),
            ("LedgerLines", "ModifiedBy") => ConvertSql("LedgerLines", "ModifiedBy"),
            ("PaymentReceipts", "CreatedBy") => ConvertSql("PaymentReceipts", "CreatedBy"),
            ("PaymentReceipts", "ModifiedBy") => ConvertSql("PaymentReceipts", "ModifiedBy"),
            ("Repairs", "CreatedBy") => ConvertSql("Repairs", "CreatedBy"),
            ("Repairs", "ModifiedBy") => ConvertSql("Repairs", "ModifiedBy"),
            ("RepairAssignments", "CreatedBy") => ConvertSql("RepairAssignments", "CreatedBy"),
            ("RepairAssignments", "ModifiedBy") => ConvertSql("RepairAssignments", "ModifiedBy"),
            ("GuestApprovals", "CreatedBy") => ConvertSql("GuestApprovals", "CreatedBy"),
            ("GuestApprovals", "ModifiedBy") => ConvertSql("GuestApprovals", "ModifiedBy"),
            ("Complaints", "CreatedBy") => ConvertSql("Complaints", "CreatedBy"),
            ("Complaints", "ModifiedBy") => ConvertSql("Complaints", "ModifiedBy"),
            ("GateEntries", "CreatedBy") => ConvertSql("GateEntries", "CreatedBy"),
            ("GateEntries", "ModifiedBy") => ConvertSql("GateEntries", "ModifiedBy"),
            ("VisitorLogs", "CreatedBy") => ConvertSql("VisitorLogs", "CreatedBy"),
            ("VisitorLogs", "ModifiedBy") => ConvertSql("VisitorLogs", "ModifiedBy"),
            ("EmailLog", "CreatedBy") => ConvertSql("EmailLog", "CreatedBy"),
            ("EmailLog", "ModifiedBy") => ConvertSql("EmailLog", "ModifiedBy"),
            ("AuditLogs", "CreatedBy") => ConvertSql("AuditLogs", "CreatedBy"),
            ("AuditLogs", "ModifiedBy") => ConvertSql("AuditLogs", "ModifiedBy"),
            _ => throw new ArgumentOutOfRangeException(nameof(table))
        };
    }

    private static string ConvertSql(string table, string column) => $"""
        UPDATE {table}
        SET {column} = COALESCE(
            (SELECT Email FROM Users WHERE Users.Id = CAST({table}.{column} AS INTEGER)),
            CASE
                WHEN CAST({table}.{column} AS TEXT) IN ('0', '') THEN 'system'
                ELSE CAST({table}.{column} AS TEXT)
            END)
        WHERE CAST({column} AS TEXT) NOT LIKE '%@%'
        """;
}
