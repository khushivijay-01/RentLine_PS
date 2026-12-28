namespace RentLine.Models;

public sealed class ApprovedVisitorQueryResult
{
    public int ExitCode { get; init; }
    public string Message { get; init; } = "";
    public IReadOnlyList<ApprovedVisitorView> Visitors { get; init; } = [];

    public static ApprovedVisitorQueryResult Success(IReadOnlyList<ApprovedVisitorView> visitors) =>
        new() { ExitCode = Helpers.ExitCode.Success, Visitors = visitors };

    public static ApprovedVisitorQueryResult Fail(CommandResult error) =>
        new() { ExitCode = error.ExitCode, Message = error.Message };
}
