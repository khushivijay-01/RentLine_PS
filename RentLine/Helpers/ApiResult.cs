using Microsoft.AspNetCore.Mvc;
using RentLine.Models;

namespace RentLine.Helpers;

public static class ApiResult
{
    public static IActionResult From(CommandResult result)
    {
        var body = new ApiMessage { Message = result.Message };
        return result.ExitCode switch
        {
            ExitCode.Success => new OkObjectResult(body),
            ExitCode.Refused => new ObjectResult(body) { StatusCode = StatusCodes.Status403Forbidden },
            _ => new BadRequestObjectResult(body)
        };
    }

    public static IActionResult From(UserQueryResult result)
    {
        if (result.ExitCode != ExitCode.Success)
        {
            return From(new CommandResult { ExitCode = result.ExitCode, Message = result.Message });
        }

        return result.User != null
            ? new OkObjectResult(result.User)
            : new OkObjectResult(result.Users);
    }

    public static IActionResult From(RoleQueryResult result)
    {
        if (result.ExitCode != ExitCode.Success)
        {
            return From(new CommandResult { ExitCode = result.ExitCode, Message = result.Message });
        }

        return result.Role != null
            ? new OkObjectResult(result.Role)
            : new OkObjectResult(result.Roles);
    }

    public static IActionResult From(BuildingStaffQueryResult result)
    {
        if (result.ExitCode != ExitCode.Success)
        {
            return From(new CommandResult { ExitCode = result.ExitCode, Message = result.Message });
        }

        return new OkObjectResult(result.Staff);
    }

    public static IActionResult From(OccupancyResult result)
    {
        if (result.ExitCode != ExitCode.Success)
        {
            return From(new CommandResult { ExitCode = result.ExitCode, Message = result.Message });
        }

        return new OkObjectResult(result);
    }

    public static IActionResult From(OccupancyApplicationQueryResult result) =>
        result.ExitCode == ExitCode.Success ? new OkObjectResult(result.Application) : From(Fail(result.ExitCode, result.Message));

    public static IActionResult From(MoveOutQueryResult result)
    {
        if (result.ExitCode != ExitCode.Success) return From(Fail(result.ExitCode, result.Message));
        return result.Request != null ? new OkObjectResult(result.Request) : new OkObjectResult(result.Requests);
    }

    public static IActionResult From(ReceiptQueryResult result) =>
        result.ExitCode == ExitCode.Success ? new OkObjectResult(result.Receipts) : From(Fail(result.ExitCode, result.Message));

    public static IActionResult From(EmailLogQueryResult result) =>
        result.ExitCode == ExitCode.Success ? new OkObjectResult(result.Notices) : From(Fail(result.ExitCode, result.Message));

    public static IActionResult From(LedgerResult result) =>
        result.ExitCode == ExitCode.Success ? new OkObjectResult(result) : From(Fail(result.ExitCode, result.Message));

    public static IActionResult From(StatementResult result) =>
        result.ExitCode == ExitCode.Success ? new OkObjectResult(result.Stay) : From(Fail(result.ExitCode, result.Message));

    public static IActionResult From(PaymentReceiptView result) =>
        result.ExitCode == ExitCode.Success ? new OkObjectResult(result) : From(Fail(result.ExitCode, result.Message));

    public static IActionResult From(ComplaintQueryResult result) =>
        result.ExitCode == ExitCode.Success ? new OkObjectResult(result.Complaints) : From(Fail(result.ExitCode, result.Message));

    public static IActionResult From(RepairQueryResult result) =>
        result.ExitCode == ExitCode.Success ? new OkObjectResult(result.Repairs) : From(Fail(result.ExitCode, result.Message));

    public static IActionResult From(GuestQueryResult result) =>
        result.ExitCode == ExitCode.Success ? new OkObjectResult(result.Guests) : From(Fail(result.ExitCode, result.Message));

    public static IActionResult From(ApprovedVisitorQueryResult result) =>
        result.ExitCode == ExitCode.Success ? new OkObjectResult(result.Visitors) : From(Fail(result.ExitCode, result.Message));

    public static IActionResult From(VisitorLogQueryResult result) =>
        result.ExitCode == ExitCode.Success ? new OkObjectResult(result.Logs) : From(Fail(result.ExitCode, result.Message));

    public static IActionResult From(GateQueryResult result) =>
        result.ExitCode == ExitCode.Success ? new OkObjectResult(result) : From(Fail(result.ExitCode, result.Message));

    private static CommandResult Fail(int exitCode, string message) =>
        new() { ExitCode = exitCode, Message = message };
}
