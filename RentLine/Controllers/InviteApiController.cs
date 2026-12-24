using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

[ApiController]
[Route("api/invite")]
public sealed class InviteApiController : ControllerBase
{
    private readonly IInviteService _invites;
    private readonly IAuthService _auth;

    public InviteApiController(IInviteService invites, IAuthService auth)
    {
        _invites = invites;
        _auth = auth;
    }

    [Authorize]
    [HttpPost]
    public IActionResult Invite(InviteRequest request)
    {
        return ApiResult.From(_invites.Invite(request));
    }

    [AllowAnonymous]
    [HttpPost("accept")]
    public IActionResult Accept(InviteAcceptRequest request)
    {
        var result = _auth.AcceptInvite(request.Email, request.Code);
        return result.Login == null ? ApiResult.From(result.Result) : Ok(result.Login);
    }

    [Authorize]
    [HttpPost("resend")]
    public IActionResult Resend(ResendRequest request)
    {
        return ApiResult.From(_invites.Resend(request.Email));
    }
}
