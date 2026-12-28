using RentLine.Models;

namespace RentLine.Services.Interfaces;

public interface IBuildingOverviewService
{
    BuildingOverviewResult Get();
}
