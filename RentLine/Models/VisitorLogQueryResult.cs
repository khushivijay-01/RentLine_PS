namespace RentLine.Models;

public sealed class VisitorLogQueryResult
{
    public int ExitCode { get; init; }
    public string Message { get; init; } = "";
    public IReadOnlyList<VisitorLogView> Logs { get; init; } = [];

    public static VisitorLogQueryResult Success(IReadOnlyList<VisitorLogView> logs) =>
        new() { ExitCode = Helpers.ExitCode.Success, Logs = logs };

    public static VisitorLogQueryResult Fail(CommandResult error) =>
        new() { ExitCode = error.ExitCode, Message = error.Message };
}
