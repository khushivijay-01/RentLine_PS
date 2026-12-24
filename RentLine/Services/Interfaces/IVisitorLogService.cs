using RentLine.Models;

namespace RentLine.Services.Interfaces;

public interface IVisitorLogService
{
    VisitorLogQueryResult Get();
    CommandResult Record(VisitorLogRequest request);
    CommandResult Update(int id, VisitorLogRequest request);
}
