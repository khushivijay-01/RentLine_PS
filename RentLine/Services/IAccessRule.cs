using RentLine.Entities;
using RentLine.Models;

namespace RentLine.Services;

public interface IAccessRule
{
    CommandResult? Check(User? actor);
}
