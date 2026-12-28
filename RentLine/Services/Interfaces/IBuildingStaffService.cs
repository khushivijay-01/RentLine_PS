using RentLine.Models;

namespace RentLine.Services.Interfaces;

public interface IBuildingStaffService
{
    BuildingStaffQueryResult GetStaff();
    CommandResult AssignStaff(BuildingStaffRequest request);
    CommandResult RemoveStaff(int userId);
}
