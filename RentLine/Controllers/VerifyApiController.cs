using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

[ApiController]
[Route("api/verify")]
public sealed class VerifyApiController : ControllerBase
{
    private readonly IAuthService _auth;

    public VerifyApiController(IAuthService auth)
    {
        _auth = auth;
    }

    [AllowAnonymous]
    [HttpPost]
    public IActionResult Verify(VerifyRequest request)
    {
        return ApiResult.From(_auth.Verify(request.Email, request.Token));
    }
}
