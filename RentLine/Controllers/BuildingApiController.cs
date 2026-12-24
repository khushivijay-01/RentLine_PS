using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

[Authorize]
[ApiController]
[Route("api/building")]
public sealed class BuildingApiController : ControllerBase
{
    private readonly IBuildingService _building;

    public BuildingApiController(IBuildingService building)
    {
        _building = building;
    }

    [HttpGet]
    public IActionResult Get([FromQuery] string? search, [FromQuery] string? createdFrom, [FromQuery] string? createdTo, [FromQuery] string? sort)
    {
        var result = _building.Get(search, createdFrom, createdTo, sort);
        return result.ExitCode == ExitCode.Success ? Ok(result) : ApiResult.From(new CommandResult { ExitCode = result.ExitCode, Message = result.Message });
    }

    [HttpPost]
    public IActionResult Create(BuildingRequest request) => ApiResult.From(_building.CreateBuilding(request));

    [HttpPut("{id:int}")]
    public IActionResult Update(int id, BuildingRequest request) => ApiResult.From(_building.UpdateBuilding(id, request));

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id) => ApiResult.From(_building.DeleteBuilding(id));

    [HttpPost("flats")]
    public IActionResult CreateFlat(FlatRequest request) => ApiResult.From(_building.CreateFlat(request));

    [HttpPut("flats/{id:int}")]
    public IActionResult UpdateFlat(int id, FlatRequest request) => ApiResult.From(_building.UpdateFlat(id, request));

    [HttpDelete("flats/{id:int}")]
    public IActionResult DeleteFlat(int id) => ApiResult.From(_building.DeleteFlat(id));
}
