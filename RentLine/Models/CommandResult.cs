namespace RentLine.Models;

public sealed class CommandResult
{
    public int ExitCode { get; init; }
    public string Message { get; init; } = "";

    public static CommandResult Success(string message) =>
        new() { ExitCode = Helpers.ExitCode.Success, Message = message };

    public static CommandResult Refused(string message) =>
        new() { ExitCode = Helpers.ExitCode.Refused, Message = message };

    public static CommandResult Invalid(string message) =>
        new() { ExitCode = Helpers.ExitCode.InvalidInput, Message = message };
}
