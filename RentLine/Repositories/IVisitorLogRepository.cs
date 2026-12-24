using RentLine.Entities;

namespace RentLine.Repositories;

public interface IVisitorLogRepository
{
    int Insert(VisitorLog log, string now, string actor);
    VisitorLog? GetById(int id);
    IReadOnlyList<VisitorLog> GetAll();
    bool Update(VisitorLog log, string now, string actor);
}
