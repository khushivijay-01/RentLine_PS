using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

[Authorize]
[ApiController]
[Route("api/roles")]
public sealed class RoleApiController : ControllerBase
{
    private readonly IRoleService _roles;

    public RoleApiController(IRoleService roles)
    {
        _roles = roles;
    }

    [HttpGet]
    public IActionResult GetAll()
    {
        return ApiResult.From(_roles.GetRoles());
    }

    [HttpGet("{id:int}")]
    public IActionResult Get(int id)
    {
        return ApiResult.From(_roles.GetRole(id));
    }

    [HttpPost]
    public IActionResult Create()
    {
        return ApiResult.From(_roles.CreateRole());
    }

    [HttpPut]
    public IActionResult Update(ChangeRoleRequest request)
    {
        return ApiResult.From(_roles.ChangeRole(request.Email, request.Role));
    }

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        return ApiResult.From(_roles.DeleteRole(id));
    }

    [HttpPost("/api/role/change")]
    public IActionResult Change(ChangeRoleRequest request)
    {
        return ApiResult.From(_roles.ChangeRole(request.Email, request.Role));
    }
}
