using RentLine.Models;

namespace RentLine.Services.Interfaces;

public interface IVisitorLogService
{
    VisitorLogQueryResult Get(string? from = null, string? to = null);
    CommandResult Record(VisitorLogRequest request);
    CommandResult Update(int id, VisitorLogRequest request);
}
