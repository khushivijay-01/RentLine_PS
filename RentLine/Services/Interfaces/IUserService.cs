using RentLine.Models;

namespace RentLine.Services.Interfaces;

public interface IUserService
{
    UserQueryResult GetUsers();
    UserQueryResult GetUser(int id);
    CommandResult UpdateUser(int id, UpdateProfileRequest request);
    CommandResult ChangeRole(string email, string role);
    CommandResult DeleteUser(string emailOrId);
}
