using RentLine.Entities;

namespace RentLine.Repositories;

public interface IComplaintRepository
{
    int Insert(Complaint complaint, string actor);
    Complaint? GetById(int id);
    IReadOnlyList<Complaint> GetAll();
    IReadOnlyList<Complaint> GetForStay(int stayId);
    Complaint? FindOpenDuplicate(int flatId, string category, string since);
    Complaint? GetLatestForStay(int stayId);
    bool Update(int id, string category, string description, string status, string now, string actor);
    bool Delete(int id);
}
