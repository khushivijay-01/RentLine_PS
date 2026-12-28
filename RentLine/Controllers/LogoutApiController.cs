using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentLine.Helpers;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

[ApiController]
[Route("api/logout")]
public sealed class LogoutApiController : ControllerBase
{
    private readonly IAuthService _auth;

    public LogoutApiController(IAuthService auth)
    {
        _auth = auth;
    }

    [Authorize]
    [HttpPost]
    public IActionResult Logout()
    {
        return ApiResult.From(_auth.LogoutForApi());
    }
}
