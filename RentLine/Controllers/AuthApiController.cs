using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthApiController : ControllerBase
{
    private readonly IAuthService _auth;

    public AuthApiController(IAuthService auth)
    {
        _auth = auth;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public IActionResult Login(LoginRequest request)
    {
        return Token(request.Email, request.Password);
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    public IActionResult Refresh(RefreshRequest request)
    {
        return FromToken(_auth.Refresh(request.Email, request.RefreshToken));
    }

    [AllowAnonymous]
    [HttpPost("transient")]
    public IActionResult Transient(ResetCodeRequest request)
    {
        return FromToken(_auth.ExchangeResetCode(request.Email, request.Code));
    }

    [AllowAnonymous]
    [HttpPost("password/reset")]
    public IActionResult RequestReset(ResetPasswordRequest request)
    {
        return ApiResult.From(_auth.RequestPasswordReset(request.Email));
    }

    [Authorize]
    [HttpPut("password")]
    public IActionResult SetPassword(ChangePasswordRequest request)
    {
        return ApiResult.From(_auth.SetPassword(request.Password));
    }

    private IActionResult Token(string email, string password)
    {
        return FromToken(_auth.LoginForApi(email, password));
    }

    private static IActionResult FromToken(TokenResult result)
    {
        return result.Login == null ? ApiResult.From(result.Result) : new OkObjectResult(result.Login);
    }
}
