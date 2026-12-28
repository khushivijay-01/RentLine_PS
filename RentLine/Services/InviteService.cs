using RentLine.EmailTemplates;
using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Repositories;
using RentLine.Services.Interfaces;

namespace RentLine.Services;

public sealed class InviteService : IInviteService
{
    private readonly IUserRepository _users;
    private readonly IRoleRepository _roles;
    private readonly IAuthService _auth;
    private readonly IEmailLogRepository _emailLog;
    private readonly IEmailSender _emailSender;
    private readonly PasswordHasher _passwordHasher;
    private readonly VerificationTokenFactory _tokenFactory;
    private readonly InviteValidator _validator;
    private readonly InviteRule _inviteRule;
    private readonly IClock _clock;

    public InviteService(
        IUserRepository users,
        IRoleRepository roles,
        IAuthService auth,
        IEmailLogRepository emailLog,
        IEmailSender emailSender,
        PasswordHasher passwordHasher,
        VerificationTokenFactory tokenFactory,
        InviteValidator validator,
        InviteRule inviteRule,
        IClock clock)
    {
        _users = users;
        _roles = roles;
        _auth = auth;
        _emailLog = emailLog;
        _emailSender = emailSender;
        _passwordHasher = passwordHasher;
        _tokenFactory = tokenFactory;
        _validator = validator;
        _inviteRule = inviteRule;
        _clock = clock;
    }

    public CommandResult Invite(InviteRequest request)
    {
        var invalid = _validator.Validate(request);
        if (invalid != null)
        {
            return invalid;
        }

        var role = _roles.GetByName(request.Role.Trim().ToUpperInvariant());
        if (role == null)
        {
            return CommandResult.Invalid("Role must be OWNER, MANAGER, GUARD, or TENANT.");
        }

        var actor = _auth.GetCurrentUser();
        var refused = _inviteRule.Check(actor, role.Id);
        if (refused != null)
        {
            return refused;
        }

        var email = request.Email.Trim().ToLowerInvariant();
        if (_users.GetByEmail(email) != null)
        {
            return CommandResult.Refused("An account with this email already exists.");
        }

        var token = _tokenFactory.Create();
        var user = CreateInvitedUser(request, email, role.Id, token);
        var userId = _users.Insert(user, Timestamp(), actor!.Email);
        var sent = SendInvite(userId, role.Name, email, user.FirstName, actor!.Email, token);
        if (!sent)
        {
            return CommandResult.Success("Invite saved. The invitation email was not sent.");
        }

        return CommandResult.Success("Invitation sent.");
    }

    public CommandResult Resend(string email)
    {
        var actor = _auth.GetCurrentUser();
        if (actor == null)
        {
            return CommandResult.Refused("Log in to invite a user.");
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return CommandResult.Invalid("Email is required.");
        }

        var user = _users.GetByEmail(email.Trim().ToLowerInvariant());
        if (user == null)
        {
            return CommandResult.Invalid("No account exists for this email.");
        }

        var refused = _inviteRule.Check(actor, user.RoleId);
        if (refused != null)
        {
            return refused;
        }

        if (user.Verified)
        {
            return CommandResult.Refused("This account is already verified.");
        }

        var token = _tokenFactory.Create();
        _users.SaveVerification(user.Id, token, InviteExpiry(), Timestamp(), actor.Email);
        var sent = SendInvite(user.Id, RoleNames.NameOf(user.RoleId), user.Email, user.FirstName, actor.Email, token);
        if (!sent)
        {
            return CommandResult.Success("The invitation email was not sent.");
        }

        return CommandResult.Success("Invitation sent.");
    }

    private User CreateInvitedUser(InviteRequest request, string email, int roleId, string token)
    {
        return new User
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = email,
            Phone = request.Phone.Trim(),
            PasswordHash = _passwordHasher.Hash(_tokenFactory.Create()),
            RoleId = roleId,
            Verified = false,
            VerificationToken = token,
            VerificationExpiry = InviteExpiry()
        };
    }

    private bool SendInvite(int userId, string role, string email, string firstName, string invitedBy, string token)
    {
        var body = InviteNotice.Body(firstName, invitedBy, token);
        var sent = _emailSender.Send(email, InviteNotice.Subject, body);
        _emailLog.Insert(
            role,
            email,
            InviteNotice.Subject,
            "Invitation email. The code is not stored.",
            userId,
            Timestamp(),
            EmailSendStatus.From(sent),
            invitedBy);
        return sent;
    }

    private string Timestamp() => _clock.UtcNow.ToString("O");

    private string InviteExpiry() => _clock.UtcNow.AddDays(AuthLimits.InviteDays).ToString("O");
}
