using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

[Authorize]
[ApiController]
[Route("api/gate")]
public sealed class GateApiController : ControllerBase
{
    private readonly IGateService _gate;

    public GateApiController(IGateService gate)
    {
        _gate = gate;
    }

    [HttpGet]
    public IActionResult Get() => ApiResult.From(_gate.GetEntries());

    [HttpGet("guests")]
    public IActionResult Guests() => ApiResult.From(_gate.GetGuests());

    [HttpGet("approved")]
    public IActionResult Approved() => ApiResult.From(_gate.GetApproved());

    [HttpPost("guests")]
    public IActionResult ApproveGuest(GuestApprovalRequest request) => ApiResult.From(_gate.ApproveGuest(request));

    [HttpPut("guests/{id:int}")]
    public IActionResult UpdateGuest(int id, GuestApprovalRequest request) => ApiResult.From(_gate.UpdateGuest(id, request));

    [HttpDelete("guests/{id:int}")]
    public IActionResult DeleteGuest(int id) => ApiResult.From(_gate.DeleteGuest(id));

    [HttpPost("check-in")]
    public IActionResult CheckIn(GateCheckInRequest request) => ApiResult.From(_gate.CheckIn(request));

    [HttpPut("{id:int}")]
    public IActionResult Update(int id, GateCheckInRequest request) => ApiResult.From(_gate.UpdateEntry(id, request));

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id) => ApiResult.From(_gate.DeleteEntry(id));
}
