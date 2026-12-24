using RentLine.EmailTemplates;
using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Repositories;
using RentLine.Services.Interfaces;

namespace RentLine.Services;

public sealed class UserService : IUserService
{
    private readonly IUserRepository _users;
    private readonly IRoleRepository _roles;
    private readonly IAuthService _auth;
    private readonly RoleChangeRule _roleChangeRule;
    private readonly UserListRule _userListRule;
    private readonly UserReadRule _userReadRule;
    private readonly UserUpdateRule _userUpdateRule;
    private readonly UserDeleteRule _userDeleteRule;
    private readonly ProfileValidator _profileValidator;
    private readonly NoticeDispatch _notices;
    private readonly IClock _clock;

    public UserService(
        IUserRepository users,
        IRoleRepository roles,
        IAuthService auth,
        RoleChangeRule roleChangeRule,
        UserListRule userListRule,
        UserReadRule userReadRule,
        UserUpdateRule userUpdateRule,
        UserDeleteRule userDeleteRule,
        ProfileValidator profileValidator,
        NoticeDispatch notices,
        IClock clock)
    {
        _users = users;
        _roles = roles;
        _auth = auth;
        _roleChangeRule = roleChangeRule;
        _userListRule = userListRule;
        _userReadRule = userReadRule;
        _userUpdateRule = userUpdateRule;
        _userDeleteRule = userDeleteRule;
        _profileValidator = profileValidator;
        _notices = notices;
        _clock = clock;
    }

    public UserQueryResult GetUsers()
    {
        var refused = _userListRule.Check(_auth.GetCurrentUser());
        if (refused != null)
        {
            return UserQueryResult.Fail(refused);
        }

        return UserQueryResult.Many(_users.GetAll().Select(ToView).ToList());
    }

    public UserQueryResult GetUser(int id)
    {
        var refused = _userReadRule.Check(_auth.GetCurrentUser(), id);
        if (refused != null)
        {
            return UserQueryResult.Fail(refused);
        }

        var user = _users.GetById(id);
        if (user == null)
        {
            return UserQueryResult.Fail(CommandResult.Invalid("No account exists for this user id."));
        }

        return UserQueryResult.One(ToView(user));
    }

    public CommandResult UpdateUser(int id, UpdateProfileRequest request)
    {
        var actor = _auth.GetCurrentUser();
        var refused = _userUpdateRule.Check(actor, id);
        if (refused != null)
        {
            return refused;
        }

        var invalid = _profileValidator.Validate(request);
        if (invalid != null)
        {
            return invalid;
        }

        _users.UpdateProfile(
            id,
            request.FirstName.Trim(),
            request.LastName.Trim(),
            request.Phone.Trim(),
            _clock.UtcNow.ToString("O"),
            actor!.Email);
        var updated = _users.GetById(id);
        var emailed = _notices.SendUser(
            updated,
            AccountNotice.Subject("profile updated"),
            AccountNotice.Body($"{request.FirstName.Trim()} {request.LastName.Trim()}", "profile updated", "Your profile details were saved."),
            id,
            actor.Email);
        return NoticeSaved.Result("Profile updated.", emailed);
    }

    public CommandResult ChangeRole(string email, string role)
    {
        var actor = _auth.GetCurrentUser();
        if (actor == null)
        {
            return CommandResult.Refused("Log in before changing a role.");
        }

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(role))
        {
            return CommandResult.Invalid("Email and role are required.");
        }

        var target = _users.GetByEmail(email.Trim().ToLowerInvariant());
        if (target == null)
        {
            return CommandResult.Invalid("No account exists for this email.");
        }

        var newRole = _roles.GetByName(role.Trim().ToUpperInvariant());
        if (newRole == null)
        {
            return CommandResult.Invalid("Role must be OWNER, MANAGER, GUARD, or TENANT.");
        }

        var refused = _roleChangeRule.Check(actor, target, newRole.Id, _users.CountOwners());
        if (refused != null)
        {
            return refused;
        }

        _users.UpdateRole(target.Id, newRole.Id, _clock.UtcNow.ToString("O"), actor.Email);
        var emailed = _notices.SendUser(
            target,
            AccountNotice.Subject("role changed"),
            AccountNotice.Body($"{target.FirstName} {target.LastName}".Trim(), "role changed", $"Your role is now {newRole.Name}."),
            target.Id,
            actor.Email);
        emailed &= _notices.SendOwners(
            AccountNotice.Subject("role changed"),
            AccountNotice.Body($"{target.FirstName} {target.LastName}".Trim(), "role changed", $"Role is now {newRole.Name}."),
            target.Id,
            actor.Email);
        return NoticeSaved.Result($"Role changed to {newRole.Name}.", emailed);
    }

    public CommandResult DeleteUser(string emailOrId)
    {
        var target = FindUser(emailOrId);
        if (target == null)
        {
            return CommandResult.Invalid("No account exists for this email or user id.");
        }

        var actor = _auth.GetCurrentUser();
        var refused = _userDeleteRule.Check(actor, target, _users.CountOwners());
        if (refused != null)
        {
            return refused;
        }

        _users.Delete(target.Id);
        if (actor != null && actor.Id == target.Id)
        {
            _auth.Logout();
        }

        var actorEmail = actor?.Email ?? target.Email;
        var emailed = true;
        if (target.Verified)
        {
            emailed = _notices.SendUser(
                target,
                AccountNotice.Subject("deleted"),
                AccountNotice.Body($"{target.FirstName} {target.LastName}".Trim(), "deleted", "This account was deleted."),
                target.Id,
                actorEmail);
        }

        emailed &= _notices.SendOwners(
            AccountNotice.Subject("deleted"),
            AccountNotice.Body($"{target.FirstName} {target.LastName}".Trim(), "deleted", "An account was deleted."),
            target.Id,
            actorEmail);
        return NoticeSaved.Result("Account deleted.", emailed);
    }

    private User? FindUser(string emailOrId)
    {
        if (string.IsNullOrWhiteSpace(emailOrId))
        {
            return null;
        }

        var value = emailOrId.Trim();
        if (int.TryParse(value, out var userId))
        {
            return _users.GetById(userId);
        }

        return _users.GetByEmail(value.ToLowerInvariant());
    }

    private static UserView ToView(User user) =>
        new()
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            Phone = user.Phone,
            RoleId = user.RoleId,
            RoleName = RoleNames.NameOf(user.RoleId),
            Verified = user.Verified
        };
}
