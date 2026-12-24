using RentLine.Entities;

namespace RentLine.Repositories;

public interface IRepairRepository
{
    int Insert(Repair repair, string now, string actor);
    Repair? GetById(int id);
    Repair? GetByComplaintId(int complaintId);
    IReadOnlyList<Repair> GetAll();
    IReadOnlyList<Repair> GetForStay(int stayId);
    bool SaveStatus(Repair repair, string now, string actor);
    void SaveAssignment(RepairAssignment assignment, string now, string actor);
    RepairAssignment? GetAssignment(int repairId);
    bool HasAssignmentOnDate(int flatId, string date);
    bool Delete(int id);
}
