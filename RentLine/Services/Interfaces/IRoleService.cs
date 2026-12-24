using RentLine.Models;

namespace RentLine.Services.Interfaces;

public interface IRoleService
{
    RoleQueryResult GetRoles();
    RoleQueryResult GetRole(int id);
    CommandResult CreateRole();
    CommandResult ChangeRole(string email, string role);
    CommandResult DeleteRole(int id);
}
