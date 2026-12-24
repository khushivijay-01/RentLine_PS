using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

[Authorize]
[ApiController]
[Route("api/repairs")]
public sealed class RepairApiController : ControllerBase
{
    private readonly IRepairService _repairs;

    public RepairApiController(IRepairService repairs)
    {
        _repairs = repairs;
    }

    [HttpGet]
    public IActionResult Get() => ApiResult.From(_repairs.Get());

    [HttpGet("{id:int}")]
    public IActionResult GetById(int id) => ApiResult.From(_repairs.GetById(id));

    [HttpPost("{id:int}/assign")]
    public IActionResult Assign(int id, RepairAssignRequest request) => ApiResult.From(_repairs.Assign(id, request));

    [HttpPut("{id:int}")]
    public IActionResult Update(int id, RepairStatusRequest request) => ApiResult.From(_repairs.UpdateStatus(id, request));

    [HttpPost("{id:int}/confirm")]
    public IActionResult Confirm(int id) => ApiResult.From(_repairs.Confirm(id));

    [HttpPost("{id:int}/dispute")]
    public IActionResult Dispute(int id) => ApiResult.From(_repairs.Dispute(id));

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id) => ApiResult.From(_repairs.Delete(id));
}
