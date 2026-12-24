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
}
