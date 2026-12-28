using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

[ApiController]
[Route("api/verify/resend")]
public sealed class ResendApiController : ControllerBase
{
    private readonly IAuthService _auth;

    public ResendApiController(IAuthService auth)
    {
        _auth = auth;
    }

    [AllowAnonymous]
    [HttpPost]
    public IActionResult Resend(ResendRequest request)
    {
        return ApiResult.From(_auth.ResendVerification(request.Email));
    }
}
