using RentLine.Entities;

namespace RentLine.Repositories;

public interface IBuildingStaffRepository
{
    IReadOnlyList<BuildingStaff> GetAssignments(int buildingId);
    bool AssignmentExists(int buildingId, int userId);
    bool InsertAssignment(BuildingStaff assignment);
    void DeleteAssignment(int buildingId, int userId);
}
