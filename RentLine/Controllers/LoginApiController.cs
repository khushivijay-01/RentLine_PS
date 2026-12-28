using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

[ApiController]
[Route("api/login")]
public sealed class LoginApiController : ControllerBase
{
    private readonly IAuthService _auth;

    public LoginApiController(IAuthService auth)
    {
        _auth = auth;
    }

    [AllowAnonymous]
    [HttpPost]

    public IActionResult Login(LoginRequest request)
    {
        var result = _auth.LoginForApi(request.Email, request.Password);
        return result.Login == null ? ApiResult.From(result.Result) : Ok(result.Login);
    }
}
