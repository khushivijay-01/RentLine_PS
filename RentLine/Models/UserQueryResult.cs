namespace RentLine.Models;

public sealed class UserQueryResult
{
    public int ExitCode { get; init; }
    public string Message { get; init; } = "";
    public UserView? User { get; init; }
    public IReadOnlyList<UserView> Users { get; init; } = [];

    public static UserQueryResult One(UserView user) =>
        new() { ExitCode = Helpers.ExitCode.Success, User = user };

    public static UserQueryResult Many(IReadOnlyList<UserView> users) =>
        new() { ExitCode = Helpers.ExitCode.Success, Users = users };

    public static UserQueryResult Fail(CommandResult error) =>
        new() { ExitCode = error.ExitCode, Message = error.Message };
}
