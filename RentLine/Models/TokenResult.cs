namespace RentLine.Models;

public sealed class TokenResult
{
    public CommandResult Result { get; init; } = CommandResult.Invalid("The command could not be finished.");
    public LoginResponse? Login { get; init; }

    public static TokenResult From(CommandResult result) => new() { Result = result };

    public static TokenResult Success(LoginResponse login, string message) =>
        new() { Result = CommandResult.Success(message), Login = login };
}
