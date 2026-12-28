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

    [HttpPost("requests")]
    public IActionResult SubmitApplication(OccupancyApplicationRequest request) =>
        ApiResult.From(_occupancy.SubmitApplication(request));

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
}
