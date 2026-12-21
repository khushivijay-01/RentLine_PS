using RentLine.Entities;

namespace RentLine.Repositories;

public interface IRoleRepository
{
    Role? GetByName(string name);
    Role? GetById(int id);
    IReadOnlyList<Role> GetAll();
}
