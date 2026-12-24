namespace RentLine.Models;

public sealed class RepairQueryResult
{
    public int ExitCode { get; init; }
    public string Message { get; init; } = "";
    public IReadOnlyList<RepairView> Repairs { get; init; } = [];

    public static RepairQueryResult Success(IReadOnlyList<RepairView> repairs) =>
        new() { ExitCode = Helpers.ExitCode.Success, Repairs = repairs };

    public static RepairQueryResult Fail(CommandResult error) =>
        new() { ExitCode = error.ExitCode, Message = error.Message };
}
