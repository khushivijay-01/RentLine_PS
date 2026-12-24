using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

[Authorize]
[ApiController]
[Route("api/complaints")]
public sealed class ComplaintApiController : ControllerBase
{
    private readonly IComplaintService _complaints;

    public ComplaintApiController(IComplaintService complaints)
    {
        _complaints = complaints;
    }

    [HttpGet]
    public IActionResult Get() => ApiResult.From(_complaints.Get());

    [HttpGet("{id:int}")]
    public IActionResult GetById(int id) => ApiResult.From(_complaints.GetById(id));

    [HttpPost]
    public IActionResult Create(ComplaintRequest request) => ApiResult.From(_complaints.Submit(request));

    [HttpPut("{id:int}")]
    public IActionResult Update(int id, ComplaintRequest request) => ApiResult.From(_complaints.Update(id, request));

    [HttpPut("{id:int}/status")]
    public IActionResult ChangeStatus(int id, ComplaintStatusRequest request) => ApiResult.From(_complaints.ChangeStatus(id, request));

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id) => ApiResult.From(_complaints.Delete(id));
}
