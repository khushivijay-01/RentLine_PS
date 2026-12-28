namespace RentLine.Models;

public sealed class ComplaintQueryResult
{
    public int ExitCode { get; init; }
    public string Message { get; init; } = "";
    public IReadOnlyList<ComplaintView> Complaints { get; init; } = [];

    public static ComplaintQueryResult Success(IReadOnlyList<ComplaintView> complaints) =>
        new() { ExitCode = Helpers.ExitCode.Success, Complaints = complaints };

    public static ComplaintQueryResult Fail(CommandResult error) =>
        new() { ExitCode = error.ExitCode, Message = error.Message };
}
