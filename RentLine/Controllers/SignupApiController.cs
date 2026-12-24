using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

[ApiController]
[Route("api/signup")]
public sealed class SignupApiController : ControllerBase
{
    private readonly IAuthService _auth;

    public SignupApiController(IAuthService auth)
    {
        _auth = auth;
    }

    [AllowAnonymous]
    [HttpPost]
    public IActionResult Signup(SignupRequest request)
    {
        return ApiResult.From(_auth.Signup(request));
    }
}
