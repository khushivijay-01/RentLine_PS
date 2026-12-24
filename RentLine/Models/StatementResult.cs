namespace RentLine.Models;

public sealed class StatementResult
{
    public int ExitCode { get; init; }
    public string Message { get; init; } = "";
    public StayAccountView? Stay { get; init; }

    public static StatementResult Success(StayAccountView stay) =>
        new() { ExitCode = Helpers.ExitCode.Success, Stay = stay };

    public static StatementResult Fail(CommandResult error) =>
        new() { ExitCode = error.ExitCode, Message = error.Message };
}
