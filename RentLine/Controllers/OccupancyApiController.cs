using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

[Authorize]
[ApiController]
[Route("api/occupancy")]
public sealed class OccupancyApiController : ControllerBase
{
    private readonly IOccupancyService _occupancy;

    public OccupancyApiController(IOccupancyService occupancy)
    {
        _occupancy = occupancy;
    }

    [HttpGet]
    public IActionResult Get() => ApiResult.From(_occupancy.Get());

    [HttpGet("requests/{requestId:int}")]
    public IActionResult GetApplication(int requestId) => ApiResult.From(_occupancy.GetApplication(requestId));

    [HttpPost("requests")]
    public IActionResult SubmitApplication(OccupancyApplicationRequest request) =>
        ApiResult.From(_occupancy.SubmitApplication(request));

    [HttpDelete("requests/{requestId:int}")]
    public IActionResult WithdrawApplication(int requestId) =>
        ApiResult.From(_occupancy.WithdrawApplication(requestId));

    [HttpPost("requests/{requestId:int}/identity-check")]
    public IActionResult MarkIdentityChecked(int requestId, IdentityCheckRequest request) =>
        ApiResult.From(_occupancy.MarkIdentityChecked(requestId, request));

    [HttpPost("requests/{requestId:int}/approve")]
    public IActionResult Approve(int requestId, OccupancyDecisionRequest request) =>
        ApiResult.From(_occupancy.ApproveApplication(requestId, request));

    [HttpPost("requests/{requestId:int}/decline")]
    public IActionResult Decline(int requestId, OccupancyDecisionRequest request) =>
        ApiResult.From(_occupancy.DeclineApplication(requestId, request));

    [HttpPost("direct-assign")]
    public IActionResult DirectAssign(DirectTenantAssignmentRequest request) =>
        ApiResult.From(_occupancy.DirectAssign(request));

    [HttpGet("move-out")]
    public IActionResult GetMoveOuts() => ApiResult.From(_occupancy.GetMoveOuts());

    [HttpGet("move-out/{requestId:int}")]
    public IActionResult GetMoveOut(int requestId) => ApiResult.From(_occupancy.GetMoveOut(requestId));

    [HttpPost("move-out")]
    public IActionResult RequestMoveOut(MoveOutRequestDto request) =>
        ApiResult.From(_occupancy.RequestMoveOut(request));

    [HttpPut("move-out/{requestId:int}")]
    public IActionResult UpdateMoveOut(int requestId, MoveOutRequestDto request) =>
        ApiResult.From(_occupancy.UpdateMoveOut(requestId, request));

    [HttpDelete("move-out/{requestId:int}")]
    public IActionResult WithdrawMoveOut(int requestId) =>
        ApiResult.From(_occupancy.WithdrawMoveOut(requestId));

    [HttpPost("move-out/{requestId:int}/approve")]
    public IActionResult ApproveMoveOut(int requestId, MoveOutDecisionRequest request) =>
        ApiResult.From(_occupancy.ApproveMoveOut(requestId, request));

    [HttpPost("move-out/{requestId:int}/decline")]
    public IActionResult DeclineMoveOut(int requestId, MoveOutDecisionRequest request) =>
        ApiResult.From(_occupancy.DeclineMoveOut(requestId, request));
}
