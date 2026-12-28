using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

[Authorize]
[ApiController]
[Route("api/building/staff")]
public sealed class BuildingStaffApiController : ControllerBase
{
    private readonly IBuildingStaffService _staff;

    public BuildingStaffApiController(IBuildingStaffService staff)
    {
        _staff = staff;
    }

    [HttpGet]
    public IActionResult Get() => ApiResult.From(_staff.GetStaff());

    [HttpPost]
    public IActionResult Assign(BuildingStaffRequest request) => ApiResult.From(_staff.AssignStaff(request));

    [HttpDelete("{userId:int}")]
    public IActionResult Remove(int userId) => ApiResult.From(_staff.RemoveStaff(userId));
}
