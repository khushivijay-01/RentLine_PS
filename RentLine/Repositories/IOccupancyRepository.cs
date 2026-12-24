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
    bool HasPendingApplication(int flatId, int tenantUserId);
    int InsertApplication(int flatId, int tenantUserId, int requestedByUserId, OccupancyApplicationRequest request, string occupantsJson, string now, string actor);
    bool MarkIdentityChecked(int requestId, bool verified, string note, string now, string actor);
    OccupancyWriteResult ApproveApplication(int requestId, string moveInDate, string now, string actor);
    bool DeclineApplication(int requestId, string reason, string now, string actor);
    OccupancyWriteResult DirectAssign(int flatId, int tenantUserId, int requestedByUserId, string moveInDate, string reason, string now, string actor);
}
