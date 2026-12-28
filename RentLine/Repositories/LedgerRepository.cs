using System.Globalization;
using Microsoft.Data.Sqlite;
using RentLine.Entities;
using RentLine.Helpers;

namespace RentLine.Repositories;

public sealed class LedgerRepository : ILedgerRepository
{
    private readonly SqliteConnectionFactory _connections;

    public LedgerRepository(SqliteConnectionFactory connections)
    {
        _connections = connections;
    }

    public int InsertLine(LedgerLine line, string actor)
    {
        using var connection = _connections.Open();
        return InsertLine(connection, null, line, actor);
    }

    public IReadOnlyList<LedgerLine> GetLines(int stayId) =>
        QueryLines(" WHERE l.StayId = $stayId ORDER BY l.PostedAt, l.Id", "$stayId", stayId);

    public IReadOnlyList<LedgerLine> GetAllLines() =>
        QueryLines(" ORDER BY l.PostedAt, l.Id");

    public bool HasCharge(int stayId, string period)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT EXISTS(SELECT 1 FROM LedgerLines WHERE StayId = $stayId AND Type = $type AND Period = $period)";
        command.Parameters.AddWithValue("$stayId", stayId);
        command.Parameters.AddWithValue("$type", LedgerTypes.Charge);
        command.Parameters.AddWithValue("$period", period);
        return Convert.ToInt32(command.ExecuteScalar()) == 1;
    }

    public bool HasLateFee(int chargeLineId)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT EXISTS(SELECT 1 FROM LedgerLines WHERE ChargeLineId = $chargeLineId AND Type = $type)";
        command.Parameters.AddWithValue("$chargeLineId", chargeLineId);
        command.Parameters.AddWithValue("$type", LedgerTypes.LateFee);
        return Convert.ToInt32(command.ExecuteScalar()) == 1;
    }

    public bool HasDeposit(int stayId)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT EXISTS(SELECT 1 FROM LedgerLines WHERE StayId = $stayId AND Type = $type)";
        command.Parameters.AddWithValue("$stayId", stayId);
        command.Parameters.AddWithValue("$type", LedgerTypes.DepositCollected);
        return Convert.ToInt32(command.ExecuteScalar()) == 1;
    }

    public PaymentReceipt? GetReceiptByKey(string key) => QueryReceipt(" WHERE r.IdempotencyKey = $key", "$key", key);

    public int InsertReceipt(PaymentReceipt receipt, string actor)
    {
        using var connection = _connections.Open();
        return InsertReceipt(connection, null, receipt, actor);
    }

    public int InsertPayment(PaymentReceipt receipt, LedgerLine line, string actor)
    {
        using var connection = _connections.Open();
        using var transaction = connection.BeginTransaction();
        var receiptId = InsertReceipt(connection, transaction, receipt, actor);
        InsertLine(connection, transaction, line, actor);
        transaction.Commit();
        return receiptId;
    }

    public PaymentReceipt? GetReceipt(int id) => QueryReceipt(" WHERE r.Id = $id", "$id", id);

    public PaymentReceipt? GetLastReceipt(int stayId) =>
        QueryReceipt(" WHERE r.StayId = $stayId ORDER BY r.Id DESC LIMIT 1", "$stayId", stayId);

    public IReadOnlyList<PaymentReceipt> GetReceipts()
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT r.Id, r.StayId, r.Amount, r.IdempotencyKey, r.Method, r.Reference, r.PaidOn, r.ReceiptNumber, f.Number
            FROM PaymentReceipts r
            JOIN Stays s ON s.Id = r.StayId
            JOIN Flats f ON f.Id = s.FlatId
            ORDER BY r.Id DESC
            """;
        using var reader = command.ExecuteReader();
        var receipts = new List<PaymentReceipt>();
        while (reader.Read()) receipts.Add(ReadReceipt(reader));
        return receipts;
    }

    private IReadOnlyList<LedgerLine> QueryLines(string where, string? parameter = null, object? value = null)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT l.Id, l.StayId, l.Type, l.Amount, l.Period, l.Reason, l.ChargeLineId, l.PostedByUserId, l.PostedAt,
                f.Number, u.FirstName, u.LastName
            FROM LedgerLines l
            JOIN Stays s ON s.Id = l.StayId
            JOIN Flats f ON f.Id = s.FlatId
            JOIN Users u ON u.Id = s.TenantUserId
            """ + where;
        if (parameter != null) command.Parameters.AddWithValue(parameter, value);
        using var reader = command.ExecuteReader();
        var lines = new List<LedgerLine>();
        while (reader.Read())
        {
            lines.Add(new LedgerLine(
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetString(2),
                decimal.Parse(reader.GetString(3), CultureInfo.InvariantCulture),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.IsDBNull(5) ? null : reader.GetString(5),
                reader.IsDBNull(6) ? null : reader.GetInt32(6),
                reader.GetInt32(7),
                reader.GetString(8),
                reader.GetString(9),
                $"{reader.GetString(10)} {reader.GetString(11)}".Trim()));
        }
        return lines;
    }

    private PaymentReceipt? QueryReceipt(string where, string parameter, object value)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT r.Id, r.StayId, r.Amount, r.IdempotencyKey, r.Method, r.Reference, r.PaidOn, r.ReceiptNumber, f.Number
            FROM PaymentReceipts r
            JOIN Stays s ON s.Id = r.StayId
            JOIN Flats f ON f.Id = s.FlatId
            """ + where;
        command.Parameters.AddWithValue(parameter, value);
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return null;
        return ReadReceipt(reader);
    }

    private static int InsertLine(SqliteConnection connection, SqliteTransaction? transaction, LedgerLine line, string actor)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO LedgerLines
                (StayId, Type, Amount, Period, Reason, ChargeLineId, PostedByUserId, PostedAt,
                 CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
            VALUES
                ($stayId, $type, $amount, $period, $reason, $chargeLineId, $postedBy, $postedAt,
                 $postedAt, $postedAt, $actor, $actor);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("$stayId", line.StayId);
        command.Parameters.AddWithValue("$type", line.Type);
        command.Parameters.AddWithValue("$amount", line.Amount.ToString(CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$period", (object?)line.Period ?? DBNull.Value);
        command.Parameters.AddWithValue("$reason", (object?)line.Reason ?? DBNull.Value);
        command.Parameters.AddWithValue("$chargeLineId", line.ChargeLineId.HasValue ? line.ChargeLineId.Value : DBNull.Value);
        command.Parameters.AddWithValue("$postedBy", line.PostedByUserId);
        command.Parameters.AddWithValue("$postedAt", line.PostedAt);
        command.Parameters.AddWithValue("$actor", actor);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static int InsertReceipt(SqliteConnection connection, SqliteTransaction? transaction, PaymentReceipt receipt, string actor)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO PaymentReceipts
                (StayId, Amount, IdempotencyKey, Method, Reference, PaidOn, ReceiptNumber,
                 CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
            VALUES
                ($stayId, $amount, $key, $method, $reference, $paidOn, $receiptNumber,
                 $now, $now, $actor, $actor);
            SELECT last_insert_rowid();
            """;
        var now = DateTime.UtcNow.ToString("O");
        command.Parameters.AddWithValue("$stayId", receipt.StayId);
        command.Parameters.AddWithValue("$amount", receipt.Amount.ToString(CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$key", receipt.IdempotencyKey);
        command.Parameters.AddWithValue("$method", receipt.Method);
        command.Parameters.AddWithValue("$reference", receipt.Reference);
        command.Parameters.AddWithValue("$paidOn", receipt.PaidOn);
        command.Parameters.AddWithValue("$receiptNumber", receipt.ReceiptNumber);
        command.Parameters.AddWithValue("$now", now);
        command.Parameters.AddWithValue("$actor", actor);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static PaymentReceipt ReadReceipt(SqliteDataReader reader) => new()
    {
        Id = reader.GetInt32(0),
        StayId = reader.GetInt32(1),
        Amount = decimal.Parse(reader.GetString(2), CultureInfo.InvariantCulture),
        IdempotencyKey = reader.GetString(3),
        Method = reader.GetString(4),
        Reference = reader.GetString(5),
        PaidOn = reader.GetString(6),
        ReceiptNumber = reader.GetString(7),
        FlatNumber = reader.GetString(8)
    };
}
