using RentLine.Entities;

namespace RentLine.Repositories;

public interface IStayRepository
{
    Stay? GetById(int stayId);
    Stay? GetCurrentByFlatId(int flatId);
    Stay? GetCurrentByTenantId(int tenantUserId);
    Stay? GetCurrentByFlatNumber(string flatNumber);
    IReadOnlyList<Stay> GetCurrentStays();
    IReadOnlyList<Stay> GetStaysForTenant(int tenantUserId);
    IReadOnlyList<Stay> GetAllStays();
    bool CloseStay(int stayId, string moveOutDate, string now, string actor);
}
