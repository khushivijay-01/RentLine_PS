namespace RentLine.Models;

public sealed class MoveOutQueryResult
{
    public int ExitCode { get; init; }
    public string Message { get; init; } = "";
    public IReadOnlyList<MoveOutRequestView> Requests { get; init; } = [];
    public MoveOutRequestView? Request { get; init; }

    public static MoveOutQueryResult Many(IReadOnlyList<MoveOutRequestView> requests) =>
        new() { ExitCode = Helpers.ExitCode.Success, Requests = requests };

    public static MoveOutQueryResult One(MoveOutRequestView request) =>
        new() { ExitCode = Helpers.ExitCode.Success, Request = request };

    public static MoveOutQueryResult Fail(CommandResult error) =>
        new() { ExitCode = error.ExitCode, Message = error.Message };
}
