using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

[Authorize]
[ApiController]
[Route("api/visitors")]
public sealed class VisitorLogApiController : ControllerBase
{
    private readonly IVisitorLogService _visitors;

    public VisitorLogApiController(IVisitorLogService visitors)
    {
        _visitors = visitors;
    }

    [HttpGet]
    public IActionResult Get([FromQuery] string? from, [FromQuery] string? to) => ApiResult.From(_visitors.Get(from, to));

    [HttpPost]
    public IActionResult Record(VisitorLogRequest request) => ApiResult.From(_visitors.Record(request));

    [HttpPut("{id:int}")]
    public IActionResult Update(int id, VisitorLogRequest request) => ApiResult.From(_visitors.Update(id, request));
}
