using RentLine.Models;

namespace RentLine.Services.Interfaces;

public interface IComplaintService
{
    ComplaintQueryResult Get();
    ComplaintQueryResult GetById(int id);
    CommandResult Submit(ComplaintRequest request);
    CommandResult Update(int id, ComplaintRequest request);
    CommandResult ChangeStatus(int id, ComplaintStatusRequest request);
    CommandResult Delete(int id);
}
