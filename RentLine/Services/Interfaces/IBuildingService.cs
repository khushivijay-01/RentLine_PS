using RentLine.Models;

namespace RentLine.Services.Interfaces;

public interface IBuildingService
{
    BuildingDataResult Get(string? search, string? createdFrom, string? createdTo, string? sort);
    CommandResult CreateBuilding(BuildingRequest request);
    CommandResult UpdateBuilding(int id, BuildingRequest request);
    CommandResult DeleteBuilding(int id);
    CommandResult CreateFlat(FlatRequest request);
    CommandResult UpdateFlat(int id, FlatRequest request);
    CommandResult DeleteFlat(int id);
}
