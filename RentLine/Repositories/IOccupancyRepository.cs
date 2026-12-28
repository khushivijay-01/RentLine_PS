using RentLine.Entities;
using RentLine.Models;

namespace RentLine.Repositories;

public interface IOccupancyRepository
{
    IReadOnlyList<Flat> GetAvailableFlats(int buildingId);
    IReadOnlyList<OccupancyApplication> GetApplications(int? tenantUserId, int? requestedByUserId);
    IReadOnlyList<CurrentOccupancy> GetCurrentOccupancy(int? tenantUserId);
    OccupancyApplication? GetApplication(int requestId);
    bool HasCurrentStayForFlat(int flatId);
    bool HasCurrentStayForTenant(int tenantUserId);
    bool HasPendingApplicationForTenant(int tenantUserId);
    int InsertApplication(int flatId, int tenantUserId, int requestedByUserId, OccupancyApplicationRequest request, string occupantsJson, string now, string actor);
    bool MarkIdentityChecked(int requestId, bool verified, string note, string now, string actor);
    OccupancyWriteResult ApproveApplication(int requestId, string moveInDate, string now, string actor);
    bool DeclineApplication(int requestId, string reason, string now, string actor);
    OccupancyWriteResult DirectAssign(int flatId, int tenantUserId, int requestedByUserId, string moveInDate, string reason, string now, string actor);
    int InsertMoveOut(int flatId, int tenantUserId, int requestedByUserId, string moveOutDate, string now, string actor);
    IReadOnlyList<MoveOutRequest> GetMoveOutRequests(int? requestedByUserId);
    MoveOutRequest? GetMoveOutRequest(int requestId);
    bool HasPendingMoveOut(int flatId);
    bool ApproveMoveOut(int requestId, string moveOutDate, string damageAmount, string note, string now, string actor);
    bool CompleteApprovedMoveOut(int stayId, int requestId, string moveOutDate, LedgerLine? damage, string damageAmount, string note, string now, string actor, out int damageId);
    bool DeclineMoveOut(int requestId, string reason, string now, string actor);
    bool WithdrawApplication(int requestId, string now, string actor);
    bool UpdateMoveOutDate(int requestId, string moveOutDate, string now, string actor);
    bool WithdrawMoveOut(int requestId, string now, string actor);
}
