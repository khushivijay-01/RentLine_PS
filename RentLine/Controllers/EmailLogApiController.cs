using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentLine.Helpers;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

[Authorize]
[ApiController]
[Route("api/email-log")]
public sealed class EmailLogApiController : ControllerBase
{
    private readonly IEmailLogService _emailLog;

    public EmailLogApiController(IEmailLogService emailLog)
    {
        _emailLog = emailLog;
    }

    [HttpGet]
    public IActionResult Get() => ApiResult.From(_emailLog.Get());
}
