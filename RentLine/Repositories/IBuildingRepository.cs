using RentLine.Entities;

namespace RentLine.Repositories;

public interface IBuildingRepository
{
    Building? GetBuilding();
    int InsertBuilding(Building building, string actor);
    void UpdateBuilding(Building building, string actor);
    void DeleteBuilding(int id);
    IReadOnlyList<Flat> GetFlats(int buildingId);
    Flat? GetFlat(int id);
    bool FlatNumberExists(int buildingId, string number, int? exceptId = null);
    bool HasFlatHistory(int flatId);
    int InsertFlat(Flat flat, string actor);
    void UpdateFlat(Flat flat, string actor);
    void DeleteFlat(int id);
}
