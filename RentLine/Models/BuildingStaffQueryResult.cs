namespace RentLine.Models;

public sealed class BuildingStaffQueryResult
{
    public int ExitCode { get; init; }
    public string Message { get; init; } = "";
    public IReadOnlyList<BuildingStaffView> Staff { get; init; } = [];

    public static BuildingStaffQueryResult Many(IReadOnlyList<BuildingStaffView> staff) =>
        new() { ExitCode = Helpers.ExitCode.Success, Staff = staff };

    public static BuildingStaffQueryResult Fail(CommandResult error) =>
        new() { ExitCode = error.ExitCode, Message = error.Message };
}
