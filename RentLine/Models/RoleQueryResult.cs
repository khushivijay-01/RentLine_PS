namespace RentLine.Models;

public sealed class RoleQueryResult
{
    public int ExitCode { get; init; }
    public string Message { get; init; } = "";
    public RoleView? Role { get; init; }
    public IReadOnlyList<RoleView> Roles { get; init; } = [];

    public static RoleQueryResult One(RoleView role) =>
        new() { ExitCode = Helpers.ExitCode.Success, Role = role };

    public static RoleQueryResult Many(IReadOnlyList<RoleView> roles) =>
        new() { ExitCode = Helpers.ExitCode.Success, Roles = roles };

    public static RoleQueryResult Fail(CommandResult error) =>
        new() { ExitCode = error.ExitCode, Message = error.Message };
}
