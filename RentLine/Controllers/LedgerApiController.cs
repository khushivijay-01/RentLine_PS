using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

[Authorize]
[ApiController]
[Route("api/ledger")]
public sealed class LedgerApiController : ControllerBase
{
    private readonly ILedgerService _ledger;

    public LedgerApiController(ILedgerService ledger)
    {
        _ledger = ledger;
    }

    [HttpGet]
    public IActionResult Get() => ApiResult.From(_ledger.Get());

    [HttpGet("statement")]
    public IActionResult Statement([FromQuery] int? stayId, [FromQuery] int? flatId, [FromQuery] string? flat) =>
        ApiResult.From(_ledger.GetStatement(stayId, flatId, flat));

    [HttpPost("deposits")]
    public IActionResult Deposit(DepositRequest request) => ApiResult.From(_ledger.RecordDeposit(request));

    [HttpPost("rent-run")]
    public IActionResult RentRun(RentRunRequest request) => ApiResult.From(_ledger.RunRent(request));

    [HttpGet("payments")]
    public IActionResult Receipts() => ApiResult.From(_ledger.GetReceipts());

    [HttpPost("payments")]
    public IActionResult Pay(PaymentRequest request) => ApiResult.From(_ledger.RecordPayment(request));

    [HttpPost("adjustments")]
    public IActionResult Adjust(AdjustmentRequest request) => ApiResult.From(_ledger.RecordAdjustment(request));

    [HttpPost("fees")]
    public IActionResult Fees(FeeRunRequest? request) => ApiResult.From(_ledger.RunFees(request ?? new FeeRunRequest()));

    [HttpPost("deposit-application")]
    public IActionResult ApplyDeposit(ApplyDepositRequest request) => ApiResult.From(_ledger.ApplyDeposit(request.StayId));
}
