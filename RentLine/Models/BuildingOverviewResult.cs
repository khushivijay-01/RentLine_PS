namespace RentLine.Models;

public sealed class BuildingOverviewResult
{
    public int ExitCode { get; init; }
    public string Message { get; init; } = "";
    public BuildingOverviewView? Overview { get; init; }

    public static BuildingOverviewResult Success(BuildingOverviewView? overview) =>
        new() { ExitCode = Helpers.ExitCode.Success, Overview = overview };

    public static BuildingOverviewResult Fail(CommandResult error) =>
        new() { ExitCode = error.ExitCode, Message = error.Message };
}
