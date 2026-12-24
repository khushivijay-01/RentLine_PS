namespace RentLine.Models;

public sealed class EmailLogQueryResult
{
    public int ExitCode { get; init; }
    public string Message { get; init; } = "";
    public IReadOnlyList<EmailLogView> Notices { get; init; } = [];

    public static EmailLogQueryResult Success(IReadOnlyList<EmailLogView> notices) =>
        new() { ExitCode = Helpers.ExitCode.Success, Notices = notices };

    public static EmailLogQueryResult Fail(CommandResult error) =>
        new() { ExitCode = error.ExitCode, Message = error.Message };
}
