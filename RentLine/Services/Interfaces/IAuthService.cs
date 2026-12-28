using RentLine.Entities;
using RentLine.Models;

namespace RentLine.Services.Interfaces;

public interface IAuthService
{
    CommandResult Signup(SignupRequest request);
    CommandResult Verify(string email, string token);
    CommandResult ResendVerification(string email);
    CommandResult Login(string email, string password);
    TokenResult LoginForApi(string email, string password);
    TokenResult Refresh(string email, string refreshToken);
    CommandResult RequestPasswordReset(string email);
    TokenResult ExchangeResetCode(string email, string code);
    TokenResult AcceptInvite(string email, string code);
    CommandResult SetPassword(string password);
    CommandResult Logout();
    CommandResult LogoutForApi();
    User? GetCurrentUser();
    ProfileView? GetCurrentProfile();
}
