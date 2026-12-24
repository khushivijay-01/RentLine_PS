using System.ComponentModel.DataAnnotations;
using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Repositories;
using RentLine.Services.Interfaces;

namespace RentLine.Services;

public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly AuthNoticeSender _notices;
    private readonly PasswordHasher _passwordHasher;
    private readonly VerificationTokenFactory _tokenFactory;
    private readonly SessionStore _sessions;
    private readonly SignupValidator _signupValidator;
    private readonly JwtTokenFactory _jwt;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;

    public AuthService(
        IUserRepository users,
        AuthNoticeSender notices,
        PasswordHasher passwordHasher,
        VerificationTokenFactory tokenFactory,
        SessionStore sessions,
        SignupValidator signupValidator,
        JwtTokenFactory jwt,
        ICurrentUser currentUser,
        IClock clock)
    {
        _users = users;
        _notices = notices;
        _passwordHasher = passwordHasher;
        _tokenFactory = tokenFactory;
        _sessions = sessions;
        _signupValidator = signupValidator;
        _jwt = jwt;
        _currentUser = currentUser;
        _clock = clock;
    }

    public CommandResult Signup(SignupRequest request)
    {
        var invalid = _signupValidator.Validate(request);
        if (invalid != null)
        {
            return invalid;
        }

        var email = request.Email.Trim().ToLowerInvariant();
        if (_users.GetByEmail(email) != null)
        {
            return CommandResult.Refused("An account with this email already exists.");
        }

        var token = _tokenFactory.Create();
        var user = CreateUnverifiedUser(request, email, token);
        var userId = _users.Insert(user, Timestamp(), email);
        var sent = _notices.SendVerification(userId, RoleNames.NameOf(user.RoleId), email, user.FirstName, token);
        if (!sent)
        {
            return CommandResult.Success("Account created. The verification email was not sent.");
        }

        return CommandResult.Success("Account created. Verify your email before login.");
    }

    public CommandResult Verify(string email, string token)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
        {
            return CommandResult.Invalid("Email and verification code are required.");
        }

        var user = _users.GetByEmail(email.Trim().ToLowerInvariant());
        if (user == null)
        {
            return CommandResult.Invalid("No account exists for this email.");
        }

        if (user.Verified)
        {
            return CommandResult.Success("This account is already verified.");
        }

        if (!TokenMatches(user, token))
        {
            return CommandResult.Invalid("The verification code is invalid or expired.");
        }

        _users.MarkVerified(user.Id, Timestamp(), user.Email);
        var verified = _users.GetById(user.Id);
        if (verified != null)
            _notices.SendAccount(verified, "verified", "Your email is verified. You can log in now.");
        return CommandResult.Success("Email verified. You can log in now.");
    }

    public CommandResult ResendVerification(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return CommandResult.Invalid("Email is required.");
        }

        var user = _users.GetByEmail(email.Trim().ToLowerInvariant());
        if (user == null)
        {
            return CommandResult.Invalid("No account exists for this email.");
        }

        if (user.Verified)
        {
            return CommandResult.Refused("This account is already verified.");
        }

        var token = _tokenFactory.Create();
        _users.SaveVerification(user.Id, token, Expiry(), Timestamp(), user.Email);
        var sent = _notices.SendVerification(user.Id, RoleNames.NameOf(user.RoleId), user.Email, user.FirstName, token);
        if (!sent)
        {
            return CommandResult.Success("The verification email was not sent.");
        }

        return CommandResult.Success("Verification email sent.");
    }

    public CommandResult Login(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return CommandResult.Invalid("Email is required.");
        }

        if (!new EmailAddressAttribute().IsValid(email.Trim()))
        {
            return CommandResult.Invalid("Enter a valid email address.");
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            return CommandResult.Invalid("Password is required.");
        }

        var user = _users.GetByEmail(email.Trim().ToLowerInvariant());
        if (user == null)
        {
            return CommandResult.Invalid("No account exists for this email.");
        }

        if (!_passwordHasher.Verify(password, user.PasswordHash))
        {
            return CommandResult.Invalid("Password is incorrect.");
        }

        if (!user.Verified)
        {
            return CommandResult.Refused("Verify your email before login.");
        }

        _sessions.Save(new UserSession
        {
            UserId = user.Id,
            Email = user.Email,
            Role = RoleNames.NameOf(user.RoleId)
        });
        _notices.SendAccount(user, "logged in", "A login was recorded for this account.");
        return CommandResult.Success(RoleNames.NameOf(user.RoleId));
    }

    public TokenResult LoginForApi(string email, string password)
    {
        var result = Login(email, password);
        if (result.ExitCode != ExitCode.Success)
        {
            return TokenResult.From(result);
        }

        var user = _users.GetByEmail(email.Trim().ToLowerInvariant());
        if (user == null)
        {
            return TokenResult.From(CommandResult.Invalid("Wrong email or password."));
        }

        return TokenResult.Success(IssueTokens(user), result.Message);
    }

    public TokenResult Refresh(string email, string refreshToken)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(refreshToken))
        {
            return TokenResult.From(CommandResult.Invalid("Email and refresh token are required."));
        }

        var user = _users.GetByEmail(email.Trim().ToLowerInvariant());
        if (user == null || !RefreshTokenMatches(user, refreshToken))
        {
            return TokenResult.From(CommandResult.Invalid("The refresh token is invalid."));
        }

        if (!IsFuture(user.RefreshTokenExpiry))
        {
            return TokenResult.From(CommandResult.Refused("The refresh token has expired."));
        }

        return TokenResult.Success(IssueTokens(user), RoleNames.NameOf(user.RoleId));
    }

    public CommandResult RequestPasswordReset(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return CommandResult.Invalid("Email is required.");
        }

        var user = _users.GetByEmail(email.Trim().ToLowerInvariant());
        if (user != null && user.Verified)
        {
            SendResetNotice(user);
        }

        return CommandResult.Success("If this account exists, a reset code was sent.");
    }

    public TokenResult ExchangeResetCode(string email, string code)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(code))
        {
            return TokenResult.From(CommandResult.Invalid("Email and reset code are required."));
        }

        var user = _users.GetByEmail(email.Trim().ToLowerInvariant());
        if (user == null || !ResetCodeMatches(user, code))
        {
            return TokenResult.From(CommandResult.Invalid("The reset code is invalid or expired."));
        }

        var login = IssueTokens(user);
        _sessions.Save(new UserSession
        {
            UserId = user.Id,
            Email = user.Email,
            Role = RoleNames.NameOf(user.RoleId)
        });
        _notices.SendAccount(user, "logged in", "A login was recorded for this account.");
        return TokenResult.Success(login, "Reset code accepted.");
    }

    public TokenResult AcceptInvite(string email, string code)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(code))
        {
            return TokenResult.From(CommandResult.Invalid("Email and invitation code are required."));
        }

        var user = _users.GetByEmail(email.Trim().ToLowerInvariant());
        if (user == null || !TokenMatches(user, code))
        {
            return TokenResult.From(CommandResult.Invalid("The invitation code is invalid or expired."));
        }

        if (!user.Verified)
        {
            _users.MarkVerified(user.Id, Timestamp(), user.Email);
            user = _users.GetById(user.Id) ?? user;
            _notices.SendAccount(user, "invitation accepted", "Your invitation was accepted.");
        }

        var login = IssueTokens(user);
        _sessions.Save(new UserSession
        {
            UserId = user.Id,
            Email = user.Email,
            Role = RoleNames.NameOf(user.RoleId)
        });
        _notices.SendAccount(user, "logged in", "A login was recorded for this account.");
        return TokenResult.Success(login, "Invitation accepted.");
    }

    public CommandResult SetPassword(string password)
    {
        var passwordError = _signupValidator.PasswordError(password);
        if (passwordError != null)
        {
            return CommandResult.Invalid(passwordError);
        }

        var user = GetCurrentUser();
        if (user == null)
        {
            return CommandResult.Refused("Log in with a reset code before choosing a new password.");
        }

        _users.UpdatePassword(user.Id, _passwordHasher.Hash(password), Timestamp(), user.Email);
        _notices.SendAccount(user, "password updated", "Your password was changed.");
        return CommandResult.Success("Password updated.");
    }

    public CommandResult Logout()
    {
        var user = GetCurrentUser();
        _sessions.Clear();
        if (user != null)
            _notices.SendAccount(user, "logged out", "A logout was recorded for this account.");
        return CommandResult.Success("Logged out.");
    }

    public User? GetCurrentUser()
    {
        var userId = _currentUser.UserId;
        return userId == null ? null : _users.GetById(userId.Value);
    }

    public ProfileView? GetCurrentProfile()
    {
        var user = GetCurrentUser();
        if (user == null)
        {
            return null;
        }

        return new ProfileView
        {
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            Phone = user.Phone,
            RoleId = user.RoleId,
            RoleName = RoleNames.NameOf(user.RoleId)
        };
    }

    private User CreateUnverifiedUser(SignupRequest request, string email, string token)
    {
        return new User
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = email,
            Phone = request.Phone.Trim(),
            PasswordHash = _passwordHasher.Hash(request.Password),
            RoleId = _users.HasOwner() ? RoleIds.Tenant : RoleIds.Owner,
            Verified = false,
            VerificationToken = token,
            VerificationExpiry = Expiry()
        };
    }

    private void SendResetNotice(User user)
    {
        var code = _tokenFactory.Create();
        _users.SaveResetToken(user.Id, _passwordHasher.Hash(code), ResetExpiry(), Timestamp(), user.Email);
        _notices.SendReset(user, code);
    }

    private bool TokenMatches(User user, string token)
    {
        if (string.IsNullOrWhiteSpace(user.VerificationToken) || !IsFuture(user.VerificationExpiry))
        {
            return false;
        }

        return string.Equals(user.VerificationToken, token.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private bool RefreshTokenMatches(User user, string refreshToken)
    {
        return !string.IsNullOrWhiteSpace(user.RefreshToken)
            && _passwordHasher.Verify(refreshToken, user.RefreshToken);
    }

    private bool ResetCodeMatches(User user, string code)
    {
        return !string.IsNullOrWhiteSpace(user.ResetToken)
            && _passwordHasher.Verify(code.Trim(), user.ResetToken)
            && IsFuture(user.ResetExpiry);
    }

    private LoginResponse IssueTokens(User user)
    {
        var refreshToken = _tokenFactory.Create();
        var refreshExpiry = _clock.UtcNow.AddDays(AuthLimits.RefreshTokenDays);
        _users.SaveRefreshToken(
            user.Id,
            _passwordHasher.Hash(refreshToken),
            refreshExpiry.ToString("O"),
            Timestamp(),
            user.Email);
        return new LoginResponse
        {
            Token = _jwt.Create(user, _clock.UtcNow.AddHours(AuthLimits.AccessTokenHours)),
            RefreshToken = refreshToken,
            RefreshTokenExpiry = refreshExpiry.ToString("O"),
            UserId = user.Id,
            Email = user.Email,
            Role = RoleNames.NameOf(user.RoleId)
        };
    }

    private bool IsFuture(string? expiryText)
    {
        return DateTime.TryParse(expiryText, null, System.Globalization.DateTimeStyles.RoundtripKind, out var expiry)
            && expiry.ToUniversalTime() >= _clock.UtcNow;
    }

    private string ResetExpiry() => _clock.UtcNow.AddMinutes(AuthLimits.ResetCodeMinutes).ToString("O");

    private string Timestamp() => _clock.UtcNow.ToString("O");

    private string Expiry() => _clock.UtcNow.AddHours(AuthLimits.VerificationHours).ToString("O");
}
