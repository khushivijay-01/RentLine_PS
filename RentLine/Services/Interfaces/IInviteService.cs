using RentLine.Models;

namespace RentLine.Services.Interfaces;

public interface IInviteService
{
    CommandResult Invite(InviteRequest request);
    CommandResult Resend(string email);
}
