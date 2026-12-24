namespace RentLine.Models;

public sealed class OccupancyApplicationQueryResult
{
    public int ExitCode { get; init; }
    public string Message { get; init; } = "";
    public OccupancyApplicationView? Application { get; init; }

    public static OccupancyApplicationQueryResult Success(OccupancyApplicationView application) =>
        new() { ExitCode = Helpers.ExitCode.Success, Application = application };

    public static OccupancyApplicationQueryResult Fail(CommandResult error) =>
        new() { ExitCode = error.ExitCode, Message = error.Message };
}
