using RentLine.Models;

namespace RentLine.Services.Interfaces;

public interface IRepairService
{
    RepairQueryResult Get();
    RepairQueryResult GetById(int id);
    CommandResult Assign(int id, RepairAssignRequest request);
    CommandResult UpdateStatus(int id, RepairStatusRequest request);
    CommandResult Confirm(int id);
    CommandResult Dispute(int id);
    CommandResult Delete(int id);
}
