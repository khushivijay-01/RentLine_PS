using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

[Authorize]
[ApiController]
[Route("api/users")]
public sealed class UserApiController : ControllerBase
{
    private readonly IUserService _users;
    private readonly IAuthService _auth;

    public UserApiController(IUserService users, IAuthService auth)
    {
        _users = users;
        _auth = auth;
    }

    [HttpGet]
    public IActionResult GetAll()
    {
        return ApiResult.From(_users.GetUsers());
    }

    [HttpGet("{id:int}")]
    public IActionResult Get(int id)
    {
        return ApiResult.From(_users.GetUser(id));
    }

    [AllowAnonymous]
    [HttpPost]
    public IActionResult Create(SignupRequest request)
    {
        return ApiResult.From(_auth.Signup(request));
    }

    [HttpPut("{id:int}")]
    public IActionResult Update(int id, UpdateProfileRequest request)
    {
        return ApiResult.From(_users.UpdateUser(id, request));
    }

    [AllowAnonymous]
    [HttpDelete("{id:int}")]
    public IActionResult DeleteById(int id)
    {
        return ApiResult.From(_users.DeleteUser(id.ToString()));
    }

    [AllowAnonymous]
    [HttpDelete]
    public IActionResult Delete([FromQuery] string? email, [FromQuery] int? id)
    {
        return ApiResult.From(_users.DeleteUser(DeleteKey(email, id)));
    }

    private static string DeleteKey(string? email, int? id)
    {
        if (!string.IsNullOrWhiteSpace(email))
        {
            return email;
        }

        return id?.ToString() ?? "";
    }
}
