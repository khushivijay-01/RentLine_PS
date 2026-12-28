using RentLine.Entities;

namespace RentLine.Repositories;

public interface IVisitorLogRepository
{
    int Insert(VisitorLog log, string now, string actor);
    VisitorLog? GetById(int id);
    IReadOnlyList<VisitorLog> GetAll();
    IReadOnlyList<VisitorLog> GetCheckedInBetween(string fromInclusive, string toExclusive);
    bool Update(VisitorLog log, string now, string actor);
}
