using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

[Authorize]
[ApiController]
[Route("api/building/overview")]
public sealed class BuildingOverviewApiController : ControllerBase
{
    private readonly IBuildingOverviewService _overview;

    public BuildingOverviewApiController(IBuildingOverviewService overview)
    {
        _overview = overview;
    }

    [HttpGet]
    public IActionResult Get()
    {
        var result = _overview.Get();
        return result.ExitCode == ExitCode.Success
            ? Ok(result.Overview)
            : ApiResult.From(new CommandResult { ExitCode = result.ExitCode, Message = result.Message });
    }
}
