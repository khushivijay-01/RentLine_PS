namespace RentLine.Models;

public sealed class OccupancyResult
{
    public int ExitCode { get; init; }
    public string Message { get; init; } = "";
    public IReadOnlyList<AvailableFlatView> AvailableFlats { get; init; } = [];
    public IReadOnlyList<OccupancyApplicationView> Applications { get; init; } = [];
    public IReadOnlyList<CurrentOccupancyView> CurrentOccupancy { get; init; } = [];

    public static OccupancyResult Success(
        IReadOnlyList<AvailableFlatView> availableFlats,
        IReadOnlyList<OccupancyApplicationView> applications,
        IReadOnlyList<CurrentOccupancyView> currentOccupancy) =>
        new()
        {
            ExitCode = Helpers.ExitCode.Success,
            AvailableFlats = availableFlats,
            Applications = applications,
            CurrentOccupancy = currentOccupancy
        };

    public static OccupancyResult Fail(CommandResult error) =>
        new() { ExitCode = error.ExitCode, Message = error.Message };
}
