using RentLine.Entities;
using RentLine.Models;
using RentLine.Repositories;
using RentLine.Services.Interfaces;

namespace RentLine.Services;

public sealed class RoleService : IRoleService
{
    private readonly IRoleRepository _roles;
    private readonly IUserService _users;
    private readonly IAuthService _auth;

    public RoleService(IRoleRepository roles, IUserService users, IAuthService auth)
    {
        _roles = roles;
        _users = users;
        _auth = auth;
    }

    public RoleQueryResult GetRoles()
    {
        var refused = RequireLogin();
        if (refused != null)
        {
            return RoleQueryResult.Fail(refused);
        }

        return RoleQueryResult.Many(_roles.GetAll().Select(ToView).ToList());
    }

    public RoleQueryResult GetRole(int id)
    {
        var refused = RequireLogin();
        if (refused != null)
        {
            return RoleQueryResult.Fail(refused);
        }

        var role = _roles.GetById(id);
        if (role == null)
        {
            return RoleQueryResult.Fail(CommandResult.Invalid("No role exists for this id."));
        }

        return RoleQueryResult.One(ToView(role));
    }

    public CommandResult CreateRole()
    {
        var refused = RequireLogin();
        return refused ?? CommandResult.Refused("Roles are fixed.");
    }

    public CommandResult ChangeRole(string email, string role)
    {
        return _users.ChangeRole(email, role);
    }

    public CommandResult DeleteRole(int id)
    {
        var refused = RequireLogin();
        return refused ?? CommandResult.Refused("Roles are fixed.");
    }

    private CommandResult? RequireLogin()
    {
        return _auth.GetCurrentUser() == null
            ? CommandResult.Refused("Log in to continue.")
            : null;
    }

    private static RoleView ToView(Role role) =>
        new() { Id = role.Id, Name = role.Name };
}
