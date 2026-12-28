using System.Globalization;
using Microsoft.Data.Sqlite;
using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Models;

namespace RentLine.Repositories;

public sealed class OccupancyRepository : IOccupancyRepository
{
    private readonly SqliteConnectionFactory _connections;

    public OccupancyRepository(SqliteConnectionFactory connections)
    {
        _connections = connections;
    }

    public IReadOnlyList<Flat> GetAvailableFlats(int buildingId)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT f.Id, f.BuildingId, f.Floor, f.Number, f.MonthlyRent, f.Furnishing, f.Description, f.CreatedAt, f.ModifiedAt
            FROM Flats f
            WHERE f.BuildingId = $buildingId
                AND NOT EXISTS (SELECT 1 FROM Stays s WHERE s.FlatId = f.Id AND s.IsCurrent = 1)
            ORDER BY f.Floor COLLATE NOCASE, f.Number COLLATE NOCASE
            """;
        command.Parameters.AddWithValue("$buildingId", buildingId);
        using var reader = command.ExecuteReader();
        var flats = new List<Flat>();
        while (reader.Read())
        {
            flats.Add(new Flat
            {
                Id = reader.GetInt32(0),
                BuildingId = reader.GetInt32(1),
                Floor = reader.GetString(2),
                Number = reader.GetString(3),
                MonthlyRent = decimal.Parse(reader.GetString(4), CultureInfo.InvariantCulture),
                Furnishing = reader.GetString(5),
                Description = reader.GetString(6),
                CreatedAt = reader.GetString(7),
                ModifiedAt = reader.GetString(8)
            });
        }
        return flats;
    }

    public IReadOnlyList<OccupancyApplication> GetApplications(int? tenantUserId, int? requestedByUserId)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT r.Id, r.FlatId, f.Number, f.Floor, r.TenantUserId, u.FirstName, u.LastName, u.Email, u.Phone,
                r.RequestedByUserId, requester.Email, r.Status, r.CreatedAt,
                a.DateOfBirth, a.Address, a.EmergencyContactName, a.EmergencyContactPhone, a.OccupantsJson,
                a.Occupation, a.RequestedMoveIn, a.NeededUntil, a.IdentityStatus, a.IdentityCheckedAt, a.IdentityCheckedBy, a.IdentityNote, a.DecisionNote
            FROM OccupancyRequests r
            JOIN Flats f ON f.Id = r.FlatId
            JOIN Users u ON u.Id = r.TenantUserId
            JOIN Users requester ON requester.Id = r.RequestedByUserId
            LEFT JOIN TenantApplications a ON a.RequestId = r.Id
            WHERE r.Kind IN ($moveInKind, $directKind)
                AND ($tenantUserId IS NULL OR r.TenantUserId = $tenantUserId)
                AND ($requestedByUserId IS NULL OR r.RequestedByUserId = $requestedByUserId)
            ORDER BY r.CreatedAt DESC, r.Id DESC
            """;
        AddKindParameters(command);
        command.Parameters.AddWithValue("$tenantUserId", tenantUserId is null ? DBNull.Value : tenantUserId.Value);
        command.Parameters.AddWithValue("$requestedByUserId", requestedByUserId is null ? DBNull.Value : requestedByUserId.Value);
        using var reader = command.ExecuteReader();
        var applications = new List<OccupancyApplication>();
        while (reader.Read()) applications.Add(ReadApplication(reader));
        return applications;
    }

    public IReadOnlyList<CurrentOccupancy> GetCurrentOccupancy(int? tenantUserId)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT s.Id, f.Number, f.Floor, u.FirstName, u.LastName, u.Email, u.Phone, s.MoveIn
            FROM Stays s
            JOIN Flats f ON f.Id = s.FlatId
            JOIN Users u ON u.Id = s.TenantUserId
            WHERE s.IsCurrent = 1 AND ($tenantUserId IS NULL OR s.TenantUserId = $tenantUserId)
            ORDER BY f.Floor COLLATE NOCASE, f.Number COLLATE NOCASE
            """;
        command.Parameters.AddWithValue("$tenantUserId", tenantUserId is null ? DBNull.Value : tenantUserId.Value);
        using var reader = command.ExecuteReader();
        var occupancy = new List<CurrentOccupancy>();
        while (reader.Read())
        {
            occupancy.Add(new CurrentOccupancy
            {
                StayId = reader.GetInt32(0),
                FlatNumber = reader.GetString(1),
                Floor = reader.GetString(2),
                TenantFirstName = reader.GetString(3),
                TenantLastName = reader.GetString(4),
                TenantEmail = reader.GetString(5),
                TenantPhone = reader.GetString(6),
                MoveIn = reader.GetString(7)
            });
        }
        return occupancy;
    }

    public OccupancyApplication? GetApplication(int requestId)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT r.Id, r.FlatId, f.Number, f.Floor, r.TenantUserId, u.FirstName, u.LastName, u.Email, u.Phone,
                r.RequestedByUserId, requester.Email, r.Status, r.CreatedAt,
                a.DateOfBirth, a.Address, a.EmergencyContactName, a.EmergencyContactPhone, a.OccupantsJson,
                a.Occupation, a.RequestedMoveIn, a.NeededUntil, a.IdentityStatus, a.IdentityCheckedAt, a.IdentityCheckedBy, a.IdentityNote, a.DecisionNote
            FROM OccupancyRequests r
            JOIN Flats f ON f.Id = r.FlatId
            JOIN Users u ON u.Id = r.TenantUserId
            JOIN Users requester ON requester.Id = r.RequestedByUserId
            LEFT JOIN TenantApplications a ON a.RequestId = r.Id
            WHERE r.Id = $requestId AND r.Kind IN ($moveInKind, $directKind)
            """;
        command.Parameters.AddWithValue("$requestId", requestId);
        AddKindParameters(command);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadApplication(reader) : null;
    }

    public bool HasCurrentStayForFlat(int flatId)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT EXISTS(SELECT 1 FROM Stays WHERE FlatId = $flatId AND IsCurrent = 1)";
        command.Parameters.AddWithValue("$flatId", flatId);
        return Convert.ToInt32(command.ExecuteScalar()) == 1;
    }

    public bool HasCurrentStayForTenant(int tenantUserId)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT EXISTS(SELECT 1 FROM Stays WHERE TenantUserId = $tenantUserId AND IsCurrent = 1)";
        command.Parameters.AddWithValue("$tenantUserId", tenantUserId);
        return Convert.ToInt32(command.ExecuteScalar()) == 1;
    }

    public bool HasPendingApplicationForTenant(int tenantUserId)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT EXISTS(
                SELECT 1 FROM OccupancyRequests
                WHERE TenantUserId = $tenantUserId
                    AND Kind = $moveInKind AND Status = $pendingStatus)
            """;
        command.Parameters.AddWithValue("$tenantUserId", tenantUserId);
        AddMoveInPendingParameters(command);
        return Convert.ToInt32(command.ExecuteScalar()) == 1;
    }

    public int InsertApplication(
        int flatId,
        int tenantUserId,
        int requestedByUserId,
        OccupancyApplicationRequest request,
        string occupantsJson,
        string now,
        string actor)
    {
        using var connection = _connections.Open();
        using var transaction = connection.BeginTransaction();
        using var requestCommand = connection.CreateCommand();
        requestCommand.Transaction = transaction;
        requestCommand.CommandText = """
            INSERT INTO OccupancyRequests
                (FlatId, TenantUserId, RequestedByUserId, Kind, Status, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
            VALUES ($flatId, $tenantUserId, $requestedByUserId, $moveInKind, $pendingStatus, $now, $now, $actor, $actor);
            SELECT last_insert_rowid();
            """;
        requestCommand.Parameters.AddWithValue("$flatId", flatId);
        requestCommand.Parameters.AddWithValue("$tenantUserId", tenantUserId);
        requestCommand.Parameters.AddWithValue("$requestedByUserId", requestedByUserId);
        AddMoveInPendingParameters(requestCommand);
        requestCommand.Parameters.AddWithValue("$now", now);
        requestCommand.Parameters.AddWithValue("$actor", actor);
        var requestId = Convert.ToInt32(requestCommand.ExecuteScalar());

        using var applicationCommand = connection.CreateCommand();
        applicationCommand.Transaction = transaction;
        applicationCommand.CommandText = """
            INSERT INTO TenantApplications
                (RequestId, DateOfBirth, Address, EmergencyContactName, EmergencyContactPhone, OccupantsJson,
                 Occupation, RequestedMoveIn, NeededUntil, IdentityStatus, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
            VALUES ($requestId, $dateOfBirth, $address, $emergencyContactName, $emergencyContactPhone, $occupantsJson,
                 $occupation, $requestedMoveIn, $neededUntil, $pendingStatus, $now, $now, $actor, $actor)
            """;
        applicationCommand.Parameters.AddWithValue("$requestId", requestId);
        applicationCommand.Parameters.AddWithValue("$dateOfBirth", request.DateOfBirth);
        applicationCommand.Parameters.AddWithValue("$address", request.Address.Trim());
        applicationCommand.Parameters.AddWithValue("$emergencyContactName", request.EmergencyContactName.Trim());
        applicationCommand.Parameters.AddWithValue("$emergencyContactPhone", request.EmergencyContactPhone.Trim());
        applicationCommand.Parameters.AddWithValue("$occupantsJson", occupantsJson);
        applicationCommand.Parameters.AddWithValue("$occupation", request.Occupation.Trim());
        applicationCommand.Parameters.AddWithValue("$requestedMoveIn", OccupancyLimits.NormalizeStayDate(request.RequestedMoveIn));
        applicationCommand.Parameters.AddWithValue("$neededUntil", OccupancyLimits.NormalizeStayDate(request.NeededUntil));
        applicationCommand.Parameters.AddWithValue("$pendingStatus", OccupancyStatuses.Pending);
        applicationCommand.Parameters.AddWithValue("$now", now);
        applicationCommand.Parameters.AddWithValue("$actor", actor);
        applicationCommand.ExecuteNonQuery();
        transaction.Commit();
        return requestId;
    }

    public bool MarkIdentityChecked(int requestId, bool verified, string note, string now, string actor)
    {
        using var connection = _connections.Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE TenantApplications
            SET IdentityStatus = $status, IdentityCheckedAt = $now, IdentityCheckedBy = $actor,
                IdentityNote = $note, ModifiedAt = $now, ModifiedBy = $actor
            WHERE RequestId = $requestId
                AND EXISTS (SELECT 1 FROM OccupancyRequests WHERE Id = $requestId AND Kind = $moveInKind AND Status = $pendingStatus)
            """;
        command.Parameters.AddWithValue("$status", verified ? OccupancyStatuses.IdentityVerified : OccupancyStatuses.IdentityRejected);
        command.Parameters.AddWithValue("$now", now);
        command.Parameters.AddWithValue("$actor", actor);
        command.Parameters.AddWithValue("$note", note.Trim());
        command.Parameters.AddWithValue("$requestId", requestId);
        AddMoveInPendingParameters(command);
        var updated = command.ExecuteNonQuery() == 1;
        if (updated)
        {
            using var requestCommand = connection.CreateCommand();
            requestCommand.Transaction = transaction;
            requestCommand.CommandText = "UPDATE OccupancyRequests SET ModifiedAt = $now, ModifiedBy = $actor WHERE Id = $requestId";
            requestCommand.Parameters.AddWithValue("$now", now);
            requestCommand.Parameters.AddWithValue("$actor", actor);
            requestCommand.Parameters.AddWithValue("$requestId", requestId);
            requestCommand.ExecuteNonQuery();
            transaction.Commit();
        }
        else
        {
            transaction.Rollback();
        }
        return updated;
    }

    public OccupancyWriteResult ApproveApplication(int requestId, string moveInDate, string now, string actor)
    {
        using var connection = _connections.Open();
        using var transaction = connection.BeginTransaction();
        var request = ReadMoveInRequest(connection, transaction, requestId);
        if (request == null) return OccupancyWriteResult.NotFound;
        if (request.Value.Status != OccupancyStatuses.Pending) return OccupancyWriteResult.NotPending;
        if (request.Value.IdentityStatus != OccupancyStatuses.IdentityVerified) return OccupancyWriteResult.ApplicationNotVerified;
        if (HasCurrentStayForFlat(connection, transaction, request.Value.FlatId)) return OccupancyWriteResult.FlatOccupied;
        if (HasCurrentStayForTenant(connection, transaction, request.Value.TenantUserId)) return OccupancyWriteResult.TenantAlreadyHasStay;

        InsertStay(connection, transaction, request.Value.FlatId, request.Value.TenantUserId, moveInDate, now, actor);
        using var update = connection.CreateCommand();
        update.Transaction = transaction;
        update.CommandText = """
            UPDATE OccupancyRequests SET Status = $approvedStatus, ModifiedAt = $now, ModifiedBy = $actor
            WHERE Id = $requestId AND Status = $pendingStatus
            """;
        update.Parameters.AddWithValue("$approvedStatus", OccupancyStatuses.Approved);
        update.Parameters.AddWithValue("$pendingStatus", OccupancyStatuses.Pending);
        update.Parameters.AddWithValue("$now", now);
        update.Parameters.AddWithValue("$actor", actor);
        update.Parameters.AddWithValue("$requestId", requestId);
        if (update.ExecuteNonQuery() != 1)
        {
            transaction.Rollback();
            return OccupancyWriteResult.NotPending;
        }
        CloseOtherApplications(connection, transaction, requestId, request.Value.FlatId, request.Value.TenantUserId, now, actor);
        transaction.Commit();
        return OccupancyWriteResult.Success;
    }

    public bool DeclineApplication(int requestId, string reason, string now, string actor)
    {
        using var connection = _connections.Open();
        using var transaction = connection.BeginTransaction();
        using var update = connection.CreateCommand();
        update.Transaction = transaction;
        update.CommandText = """
            UPDATE OccupancyRequests SET Status = $declinedStatus, ModifiedAt = $now, ModifiedBy = $actor
            WHERE Id = $requestId AND Kind = $moveInKind AND Status = $pendingStatus
            """;
        update.Parameters.AddWithValue("$declinedStatus", OccupancyStatuses.Declined);
        AddMoveInPendingParameters(update);
        update.Parameters.AddWithValue("$now", now);
        update.Parameters.AddWithValue("$actor", actor);
        update.Parameters.AddWithValue("$requestId", requestId);
        if (update.ExecuteNonQuery() != 1)
        {
            transaction.Rollback();
            return false;
        }
        using var details = connection.CreateCommand();
        details.Transaction = transaction;
        details.CommandText = "UPDATE TenantApplications SET DecisionNote = $reason, ModifiedAt = $now, ModifiedBy = $actor WHERE RequestId = $requestId";
        details.Parameters.AddWithValue("$reason", reason.Trim());
        details.Parameters.AddWithValue("$now", now);
        details.Parameters.AddWithValue("$actor", actor);
        details.Parameters.AddWithValue("$requestId", requestId);
        details.ExecuteNonQuery();
        transaction.Commit();
        return true;
    }

    public OccupancyWriteResult DirectAssign(int flatId, int tenantUserId, int requestedByUserId, string moveInDate, string reason, string now, string actor)
    {
        using var connection = _connections.Open();
        using var transaction = connection.BeginTransaction();
        if (HasCurrentStayForFlat(connection, transaction, flatId)) return OccupancyWriteResult.FlatOccupied;
        if (HasCurrentStayForTenant(connection, transaction, tenantUserId)) return OccupancyWriteResult.TenantAlreadyHasStay;

        using var request = connection.CreateCommand();
        request.Transaction = transaction;
        request.CommandText = """
            INSERT INTO OccupancyRequests
                (FlatId, TenantUserId, RequestedByUserId, Kind, Status, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
            VALUES ($flatId, $tenantUserId, $requestedByUserId, $directKind, $approvedStatus, $now, $now, $actor, $actor);
            SELECT last_insert_rowid();
            """;
        request.Parameters.AddWithValue("$flatId", flatId);
        request.Parameters.AddWithValue("$tenantUserId", tenantUserId);
        request.Parameters.AddWithValue("$requestedByUserId", requestedByUserId);
        request.Parameters.AddWithValue("$directKind", OccupancyStatuses.DirectAssignment);
        request.Parameters.AddWithValue("$approvedStatus", OccupancyStatuses.Approved);
        request.Parameters.AddWithValue("$now", now);
        request.Parameters.AddWithValue("$actor", actor);
        var requestId = Convert.ToInt32(request.ExecuteScalar());

        using var application = connection.CreateCommand();
        application.Transaction = transaction;
        application.CommandText = """
            INSERT INTO TenantApplications
                (RequestId, DateOfBirth, Address, EmergencyContactName, EmergencyContactPhone, OccupantsJson,
                 Occupation, RequestedMoveIn, NeededUntil, IdentityStatus, IdentityNote, DecisionNote, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
            VALUES ($requestId, '', '', '', '', '[]', '', '', '', $bypassedStatus, $reason, $reason, $now, $now, $actor, $actor)
            """;
        application.Parameters.AddWithValue("$requestId", requestId);
        application.Parameters.AddWithValue("$bypassedStatus", OccupancyStatuses.IdentityBypassed);
        application.Parameters.AddWithValue("$reason", reason.Trim());
        application.Parameters.AddWithValue("$now", now);
        application.Parameters.AddWithValue("$actor", actor);
        application.ExecuteNonQuery();

        InsertStay(connection, transaction, flatId, tenantUserId, moveInDate, now, actor);
        CloseOtherApplications(connection, transaction, requestId, flatId, tenantUserId, now, actor);
        transaction.Commit();
        return OccupancyWriteResult.Success;
    }

    public int InsertMoveOut(int flatId, int tenantUserId, int requestedByUserId, string moveOutDate, string now, string actor)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO OccupancyRequests
                (FlatId, TenantUserId, RequestedByUserId, Kind, Status, MoveDate, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
            VALUES ($flatId, $tenantUserId, $requestedByUserId, $moveOutKind, $pendingStatus, $moveDate, $now, $now, $actor, $actor);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("$flatId", flatId);
        command.Parameters.AddWithValue("$tenantUserId", tenantUserId);
        command.Parameters.AddWithValue("$requestedByUserId", requestedByUserId);
        command.Parameters.AddWithValue("$moveOutKind", OccupancyStatuses.MoveOut);
        command.Parameters.AddWithValue("$pendingStatus", OccupancyStatuses.Pending);
        command.Parameters.AddWithValue("$moveDate", moveOutDate);
        command.Parameters.AddWithValue("$now", now);
        command.Parameters.AddWithValue("$actor", actor);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public IReadOnlyList<MoveOutRequest> GetMoveOutRequests(int? requestedByUserId)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT r.Id, r.FlatId, r.TenantUserId, f.Number, f.Floor, u.FirstName, u.LastName, u.Email,
                requester.Email, r.Status, r.MoveDate, r.DamageAmount, r.DecisionNote, r.CreatedAt
            FROM OccupancyRequests r
            JOIN Flats f ON f.Id = r.FlatId
            JOIN Users u ON u.Id = r.TenantUserId
            JOIN Users requester ON requester.Id = r.RequestedByUserId
            WHERE r.Kind = $moveOutKind
                AND ($requestedByUserId IS NULL OR r.RequestedByUserId = $requestedByUserId)
            ORDER BY r.CreatedAt DESC, r.Id DESC
            """;
        command.Parameters.AddWithValue("$moveOutKind", OccupancyStatuses.MoveOut);
        command.Parameters.AddWithValue("$requestedByUserId", requestedByUserId is null ? DBNull.Value : requestedByUserId.Value);
        using var reader = command.ExecuteReader();
        var requests = new List<MoveOutRequest>();
        while (reader.Read()) requests.Add(ReadMoveOut(reader));
        return requests;
    }

    public MoveOutRequest? GetMoveOutRequest(int requestId)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT r.Id, r.FlatId, r.TenantUserId, f.Number, f.Floor, u.FirstName, u.LastName, u.Email,
                requester.Email, r.Status, r.MoveDate, r.DamageAmount, r.DecisionNote, r.CreatedAt
            FROM OccupancyRequests r
            JOIN Flats f ON f.Id = r.FlatId
            JOIN Users u ON u.Id = r.TenantUserId
            JOIN Users requester ON requester.Id = r.RequestedByUserId
            WHERE r.Id = $requestId AND r.Kind = $moveOutKind
            """;
        command.Parameters.AddWithValue("$requestId", requestId);
        command.Parameters.AddWithValue("$moveOutKind", OccupancyStatuses.MoveOut);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadMoveOut(reader) : null;
    }

    public bool HasPendingMoveOut(int flatId)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT EXISTS(
                SELECT 1 FROM OccupancyRequests
                WHERE FlatId = $flatId AND Kind = $moveOutKind AND Status = $pendingStatus)
            """;
        command.Parameters.AddWithValue("$flatId", flatId);
        command.Parameters.AddWithValue("$moveOutKind", OccupancyStatuses.MoveOut);
        command.Parameters.AddWithValue("$pendingStatus", OccupancyStatuses.Pending);
        return Convert.ToInt32(command.ExecuteScalar()) == 1;
    }

    public bool ApproveMoveOut(int requestId, string moveOutDate, string damageAmount, string note, string now, string actor)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE OccupancyRequests
            SET Status = $approvedStatus, MoveDate = $moveDate, DamageAmount = $damageAmount, DecisionNote = $note,
                ModifiedAt = $now, ModifiedBy = $actor
            WHERE Id = $requestId AND Kind = $moveOutKind AND Status = $pendingStatus
            """;
        command.Parameters.AddWithValue("$approvedStatus", OccupancyStatuses.Approved);
        command.Parameters.AddWithValue("$moveDate", moveOutDate);
        command.Parameters.AddWithValue("$damageAmount", damageAmount);
        command.Parameters.AddWithValue("$note", note);
        command.Parameters.AddWithValue("$now", now);
        command.Parameters.AddWithValue("$actor", actor);
        command.Parameters.AddWithValue("$requestId", requestId);
        command.Parameters.AddWithValue("$moveOutKind", OccupancyStatuses.MoveOut);
        command.Parameters.AddWithValue("$pendingStatus", OccupancyStatuses.Pending);
        return command.ExecuteNonQuery() == 1;
    }

    public bool CompleteApprovedMoveOut(int stayId, int requestId, string moveOutDate, LedgerLine? damage, string damageAmount, string note, string now, string actor, out int damageId)
    {
        damageId = 0;
        using var connection = _connections.Open();
        using var transaction = connection.BeginTransaction();

        using var closeStay = connection.CreateCommand();
        closeStay.Transaction = transaction;
        closeStay.CommandText = """
            UPDATE Stays SET MoveOut = $moveOut, IsCurrent = 0, ModifiedAt = $now, ModifiedBy = $actor
            WHERE Id = $stayId AND IsCurrent = 1
            """;
        closeStay.Parameters.AddWithValue("$moveOut", moveOutDate);
        closeStay.Parameters.AddWithValue("$now", now);
        closeStay.Parameters.AddWithValue("$actor", actor);
        closeStay.Parameters.AddWithValue("$stayId", stayId);
        if (closeStay.ExecuteNonQuery() != 1) return false;

        if (damage != null)
        {
            using var damageCommand = connection.CreateCommand();
            damageCommand.Transaction = transaction;
            damageCommand.CommandText = """
                INSERT INTO LedgerLines
                    (StayId, Type, Amount, Period, Reason, ChargeLineId, PostedByUserId, PostedAt,
                     CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
                VALUES
                    ($stayId, $type, $amount, $period, $reason, $chargeLineId, $postedBy, $postedAt,
                     $postedAt, $postedAt, $actor, $actor);
                SELECT last_insert_rowid();
                """;
            damageCommand.Parameters.AddWithValue("$stayId", damage.StayId);
            damageCommand.Parameters.AddWithValue("$type", damage.Type);
            damageCommand.Parameters.AddWithValue("$amount", damage.Amount.ToString(CultureInfo.InvariantCulture));
            damageCommand.Parameters.AddWithValue("$period", (object?)damage.Period ?? DBNull.Value);
            damageCommand.Parameters.AddWithValue("$reason", (object?)damage.Reason ?? DBNull.Value);
            damageCommand.Parameters.AddWithValue("$chargeLineId", damage.ChargeLineId.HasValue ? damage.ChargeLineId.Value : DBNull.Value);
            damageCommand.Parameters.AddWithValue("$postedBy", damage.PostedByUserId);
            damageCommand.Parameters.AddWithValue("$postedAt", damage.PostedAt);
            damageCommand.Parameters.AddWithValue("$actor", actor);
            damageId = Convert.ToInt32(damageCommand.ExecuteScalar());
        }

        using var approve = connection.CreateCommand();
        approve.Transaction = transaction;
        approve.CommandText = """
            UPDATE OccupancyRequests
            SET Status = $approvedStatus, MoveDate = $moveDate, DamageAmount = $damageAmount, DecisionNote = $note,
                ModifiedAt = $now, ModifiedBy = $actor
            WHERE Id = $requestId AND Kind = $moveOutKind AND Status = $pendingStatus
            """;
        approve.Parameters.AddWithValue("$approvedStatus", OccupancyStatuses.Approved);
        approve.Parameters.AddWithValue("$moveDate", moveOutDate);
        approve.Parameters.AddWithValue("$damageAmount", damageAmount);
        approve.Parameters.AddWithValue("$note", note);
        approve.Parameters.AddWithValue("$now", now);
        approve.Parameters.AddWithValue("$actor", actor);
        approve.Parameters.AddWithValue("$requestId", requestId);
        approve.Parameters.AddWithValue("$moveOutKind", OccupancyStatuses.MoveOut);
        approve.Parameters.AddWithValue("$pendingStatus", OccupancyStatuses.Pending);
        if (approve.ExecuteNonQuery() != 1) return false;

        transaction.Commit();
        return true;
    }

    public bool DeclineMoveOut(int requestId, string reason, string now, string actor)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE OccupancyRequests
            SET Status = $declinedStatus, DecisionNote = $reason, ModifiedAt = $now, ModifiedBy = $actor
            WHERE Id = $requestId AND Kind = $moveOutKind AND Status = $pendingStatus
            """;
        command.Parameters.AddWithValue("$declinedStatus", OccupancyStatuses.Declined);
        command.Parameters.AddWithValue("$reason", reason);
        command.Parameters.AddWithValue("$now", now);
        command.Parameters.AddWithValue("$actor", actor);
        command.Parameters.AddWithValue("$requestId", requestId);
        command.Parameters.AddWithValue("$moveOutKind", OccupancyStatuses.MoveOut);
        command.Parameters.AddWithValue("$pendingStatus", OccupancyStatuses.Pending);
        return command.ExecuteNonQuery() == 1;
    }

    public bool WithdrawApplication(int requestId, string now, string actor)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE OccupancyRequests SET Status = $withdrawnStatus, ModifiedAt = $now, ModifiedBy = $actor
            WHERE Id = $requestId AND Kind = $moveInKind AND Status = $pendingStatus
            """;
        command.Parameters.AddWithValue("$withdrawnStatus", OccupancyStatuses.Withdrawn);
        AddMoveInPendingParameters(command);
        command.Parameters.AddWithValue("$now", now);
        command.Parameters.AddWithValue("$actor", actor);
        command.Parameters.AddWithValue("$requestId", requestId);
        return command.ExecuteNonQuery() == 1;
    }

    public bool UpdateMoveOutDate(int requestId, string moveOutDate, string now, string actor)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE OccupancyRequests
            SET MoveDate = $moveDate, ModifiedAt = $now, ModifiedBy = $actor
            WHERE Id = $requestId AND Kind = $moveOutKind AND Status = $pendingStatus
            """;
        command.Parameters.AddWithValue("$moveDate", moveOutDate);
        command.Parameters.AddWithValue("$now", now);
        command.Parameters.AddWithValue("$actor", actor);
        command.Parameters.AddWithValue("$requestId", requestId);
        command.Parameters.AddWithValue("$moveOutKind", OccupancyStatuses.MoveOut);
        command.Parameters.AddWithValue("$pendingStatus", OccupancyStatuses.Pending);
        return command.ExecuteNonQuery() == 1;
    }

    public bool WithdrawMoveOut(int requestId, string now, string actor)
    {
        using var connection = _connections.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE OccupancyRequests
            SET Status = $withdrawnStatus, ModifiedAt = $now, ModifiedBy = $actor
            WHERE Id = $requestId AND Kind = $moveOutKind AND Status = $pendingStatus
            """;
        command.Parameters.AddWithValue("$withdrawnStatus", OccupancyStatuses.Withdrawn);
        command.Parameters.AddWithValue("$now", now);
        command.Parameters.AddWithValue("$actor", actor);
        command.Parameters.AddWithValue("$requestId", requestId);
        command.Parameters.AddWithValue("$moveOutKind", OccupancyStatuses.MoveOut);
        command.Parameters.AddWithValue("$pendingStatus", OccupancyStatuses.Pending);
        return command.ExecuteNonQuery() == 1;
    }

    private static MoveOutRequest ReadMoveOut(SqliteDataReader reader) => new()
    {
        RequestId = reader.GetInt32(0),
        FlatId = reader.GetInt32(1),
        TenantUserId = reader.GetInt32(2),
        FlatNumber = reader.GetString(3),
        Floor = reader.GetString(4),
        TenantName = $"{reader.GetString(5)} {reader.GetString(6)}".Trim(),
        TenantEmail = reader.GetString(7),
        RequestedByEmail = reader.GetString(8),
        Status = reader.GetString(9),
        MoveDate = reader.IsDBNull(10) ? null : reader.GetString(10),
        DamageAmount = reader.IsDBNull(11) ? null : reader.GetString(11),
        DecisionNote = reader.IsDBNull(12) ? null : reader.GetString(12),
        CreatedAt = reader.GetString(13)
    };

    private static OccupancyApplication ReadApplication(SqliteDataReader reader) => new()
    {
        RequestId = reader.GetInt32(0),
        FlatId = reader.GetInt32(1),
        FlatNumber = reader.GetString(2),
        Floor = reader.GetString(3),
        TenantUserId = reader.GetInt32(4),
        TenantFirstName = reader.GetString(5),
        TenantLastName = reader.GetString(6),
        TenantEmail = reader.GetString(7),
        TenantPhone = reader.GetString(8),
        RequestedByUserId = reader.GetInt32(9),
        RequestedByEmail = reader.GetString(10),
        Status = reader.GetString(11),
        CreatedAt = reader.GetString(12),
        DateOfBirth = reader.IsDBNull(13) ? "" : reader.GetString(13),
        Address = reader.IsDBNull(14) ? "" : reader.GetString(14),
        EmergencyContactName = reader.IsDBNull(15) ? "" : reader.GetString(15),
        EmergencyContactPhone = reader.IsDBNull(16) ? "" : reader.GetString(16),
        OccupantsJson = reader.IsDBNull(17) ? "[]" : reader.GetString(17),
        Occupation = reader.IsDBNull(18) ? "" : reader.GetString(18),
        RequestedMoveIn = reader.IsDBNull(19) ? "" : reader.GetString(19),
        NeededUntil = reader.IsDBNull(20) ? "" : reader.GetString(20),
        IdentityStatus = reader.IsDBNull(21) ? OccupancyStatuses.Pending : reader.GetString(21),
        IdentityCheckedAt = reader.IsDBNull(22) ? null : reader.GetString(22),
        IdentityCheckedBy = reader.IsDBNull(23) ? null : reader.GetString(23),
        IdentityNote = reader.IsDBNull(24) ? null : reader.GetString(24),
        DecisionNote = reader.IsDBNull(25) ? null : reader.GetString(25)
    };

    private static (int FlatId, int TenantUserId, string Status, string IdentityStatus)? ReadMoveInRequest(
        SqliteConnection connection,
        SqliteTransaction transaction,
        int requestId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT r.FlatId, r.TenantUserId, r.Status, a.IdentityStatus
            FROM OccupancyRequests r
            LEFT JOIN TenantApplications a ON a.RequestId = r.Id
            WHERE r.Id = $requestId AND r.Kind = $moveInKind
            """;
        command.Parameters.AddWithValue("$requestId", requestId);
        command.Parameters.AddWithValue("$moveInKind", OccupancyStatuses.MoveIn);
        using var reader = command.ExecuteReader();
        return reader.Read()
            ? (reader.GetInt32(0), reader.GetInt32(1), reader.GetString(2), reader.IsDBNull(3) ? "" : reader.GetString(3))
            : null;
    }

    private static bool HasCurrentStayForFlat(SqliteConnection connection, SqliteTransaction transaction, int flatId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT EXISTS(SELECT 1 FROM Stays WHERE FlatId = $flatId AND IsCurrent = 1)";
        command.Parameters.AddWithValue("$flatId", flatId);
        return Convert.ToInt32(command.ExecuteScalar()) == 1;
    }

    private static bool HasCurrentStayForTenant(SqliteConnection connection, SqliteTransaction transaction, int tenantUserId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT EXISTS(SELECT 1 FROM Stays WHERE TenantUserId = $tenantUserId AND IsCurrent = 1)";
        command.Parameters.AddWithValue("$tenantUserId", tenantUserId);
        return Convert.ToInt32(command.ExecuteScalar()) == 1;
    }

    private static void InsertStay(
        SqliteConnection connection,
        SqliteTransaction transaction,
        int flatId,
        int tenantUserId,
        string moveInDate,
        string now,
        string actor)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO Stays
                (FlatId, TenantUserId, MoveIn, IsCurrent, CreatedAt, ModifiedAt, CreatedBy, ModifiedBy)
            VALUES ($flatId, $tenantUserId, $moveInDate, 1, $now, $now, $actor, $actor)
            """;
        command.Parameters.AddWithValue("$flatId", flatId);
        command.Parameters.AddWithValue("$tenantUserId", tenantUserId);
        command.Parameters.AddWithValue("$moveInDate", moveInDate);
        command.Parameters.AddWithValue("$now", now);
        command.Parameters.AddWithValue("$actor", actor);
        command.ExecuteNonQuery();
    }

    private static void CloseOtherApplications(
        SqliteConnection connection,
        SqliteTransaction transaction,
        int assignedRequestId,
        int flatId,
        int tenantUserId,
        string now,
        string actor)
    {
        CloseApplicationsForFlat(connection, transaction, assignedRequestId, flatId, now, actor);
        CloseApplicationsForTenant(connection, transaction, assignedRequestId, tenantUserId, now, actor);
    }

    private static void CloseApplicationsForFlat(
        SqliteConnection connection,
        SqliteTransaction transaction,
        int assignedRequestId,
        int flatId,
        string now,
        string actor)
    {
        CloseMatchingApplications(
            connection,
            transaction,
            assignedRequestId,
            """
            UPDATE TenantApplications
            SET DecisionNote = $note, ModifiedAt = $now, ModifiedBy = $actor
            WHERE RequestId IN (
                SELECT Id FROM OccupancyRequests
                WHERE Id <> $assignedRequestId AND FlatId = $flatId AND Kind = $moveInKind AND Status = $pendingStatus)
            """,
            """
            UPDATE OccupancyRequests SET Status = $status, ModifiedAt = $now, ModifiedBy = $actor
            WHERE Id <> $assignedRequestId AND FlatId = $flatId AND Kind = $moveInKind AND Status = $pendingStatus
            """,
            "$flatId",
            flatId,
            OccupancyStatuses.Declined,
            OccupancyStatuses.FlatAssignedToAnotherTenant,
            now,
            actor);
    }

    private static void CloseApplicationsForTenant(
        SqliteConnection connection,
        SqliteTransaction transaction,
        int assignedRequestId,
        int tenantUserId,
        string now,
        string actor)
    {
        CloseMatchingApplications(
            connection,
            transaction,
            assignedRequestId,
            """
            UPDATE TenantApplications
            SET DecisionNote = $note, ModifiedAt = $now, ModifiedBy = $actor
            WHERE RequestId IN (
                SELECT Id FROM OccupancyRequests
                WHERE Id <> $assignedRequestId AND TenantUserId = $tenantUserId AND Kind = $moveInKind AND Status = $pendingStatus)
            """,
            """
            UPDATE OccupancyRequests SET Status = $status, ModifiedAt = $now, ModifiedBy = $actor
            WHERE Id <> $assignedRequestId AND TenantUserId = $tenantUserId AND Kind = $moveInKind AND Status = $pendingStatus
            """,
            "$tenantUserId",
            tenantUserId,
            OccupancyStatuses.Withdrawn,
            OccupancyStatuses.TenantAssignedToAnotherFlat,
            now,
            actor);
    }

    private static void CloseMatchingApplications(
        SqliteConnection connection,
        SqliteTransaction transaction,
        int assignedRequestId,
        string detailsSql,
        string requestsSql,
        string matchParameter,
        int matchValue,
        string status,
        string note,
        string now,
        string actor)
    {
        using var details = connection.CreateCommand();
        details.Transaction = transaction;
        details.CommandText = detailsSql;
        details.Parameters.AddWithValue("$note", note);
        details.Parameters.AddWithValue("$now", now);
        details.Parameters.AddWithValue("$actor", actor);
        details.Parameters.AddWithValue("$assignedRequestId", assignedRequestId);
        details.Parameters.AddWithValue(matchParameter, matchValue);
        AddMoveInPendingParameters(details);
        details.ExecuteNonQuery();

        using var requests = connection.CreateCommand();
        requests.Transaction = transaction;
        requests.CommandText = requestsSql;
        requests.Parameters.AddWithValue("$status", status);
        requests.Parameters.AddWithValue("$now", now);
        requests.Parameters.AddWithValue("$actor", actor);
        requests.Parameters.AddWithValue("$assignedRequestId", assignedRequestId);
        requests.Parameters.AddWithValue(matchParameter, matchValue);
        AddMoveInPendingParameters(requests);
        requests.ExecuteNonQuery();
    }

    private static void AddKindParameters(SqliteCommand command)
    {
        command.Parameters.AddWithValue("$moveInKind", OccupancyStatuses.MoveIn);
        command.Parameters.AddWithValue("$directKind", OccupancyStatuses.DirectAssignment);
    }

    private static void AddMoveInPendingParameters(SqliteCommand command)
    {
        command.Parameters.AddWithValue("$moveInKind", OccupancyStatuses.MoveIn);
        command.Parameters.AddWithValue("$pendingStatus", OccupancyStatuses.Pending);
    }
}
