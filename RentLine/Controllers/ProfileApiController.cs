using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

[Authorize]
[ApiController]
[Route("api/profile")]
public sealed class ProfileApiController : ControllerBase
{
    private readonly IAuthService _auth;
    private readonly IUserService _users;

    public ProfileApiController(IAuthService auth, IUserService users)
    {
        _auth = auth;
        _users = users;
    }

    [HttpGet]
    public IActionResult Get()
    {
        var profile = _auth.GetCurrentProfile();
        if (profile == null)
        {
            return ApiResult.From(CommandResult.Refused("Log in to continue."));
        }

        return Ok(profile);
    }

    [AllowAnonymous]
    [HttpPost]
    public IActionResult Create(SignupRequest request)
    {
        return ApiResult.From(_auth.Signup(request));
    }

    [HttpPut]
    public IActionResult Update(UpdateProfileRequest request)
    {
        var user = _auth.GetCurrentUser();
        if (user == null)
        {
            return ApiResult.From(CommandResult.Refused("Log in to continue."));
        }

        return ApiResult.From(_users.UpdateUser(user.Id, request));
    }

    [HttpDelete]
    public IActionResult Delete()
    {
        var user = _auth.GetCurrentUser();
        if (user == null)
        {
            return ApiResult.From(CommandResult.Refused("Log in to continue."));
        }

        return ApiResult.From(_users.DeleteUser(user.Id.ToString()));
    }
}
