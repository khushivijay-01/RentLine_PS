namespace RentLine.Models;

public sealed class BuildingDataResult
{
    public int ExitCode { get; init; }
    public string Message { get; init; } = "";
    public BuildingView? Building { get; init; }
    public IReadOnlyList<FlatView> Flats { get; init; } = [];
    public int FlatCount { get; init; }

    public static BuildingDataResult Success(BuildingView? building, IReadOnlyList<FlatView> flats, int flatCount) =>
        new() { ExitCode = Helpers.ExitCode.Success, Building = building, Flats = flats, FlatCount = flatCount };

    public static BuildingDataResult Fail(CommandResult error) =>
        new() { ExitCode = error.ExitCode, Message = error.Message };
}
