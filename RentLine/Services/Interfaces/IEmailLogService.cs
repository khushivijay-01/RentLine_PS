using RentLine.Models;

namespace RentLine.Services.Interfaces;

public interface IEmailLogService
{
    EmailLogQueryResult Get();
}
