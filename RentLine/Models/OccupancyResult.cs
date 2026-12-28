namespace RentLine.Models;

public sealed class OccupancyResult
{
    public int ExitCode { get; init; }
    public string Message { get; init; } = "";
    public IReadOnlyList<AvailableFlatView> AvailableFlats { get; init; } = [];
    public IReadOnlyList<VacantFlatView> VacantFlats { get; init; } = [];
    public IReadOnlyList<OccupancyApplicationView> Applications { get; init; } = [];
    public IReadOnlyList<CurrentOccupancyView> CurrentOccupancy { get; init; } = [];
    public IReadOnlyList<MoveOutRequestView> MoveOutRequests { get; init; } = [];

    public static OccupancyResult Success(
        IReadOnlyList<AvailableFlatView> availableFlats,
        IReadOnlyList<OccupancyApplicationView> applications,
        IReadOnlyList<CurrentOccupancyView> currentOccupancy,
        IReadOnlyList<MoveOutRequestView>? moveOutRequests = null,
        IReadOnlyList<VacantFlatView>? vacantFlats = null) =>
        new()
        {
            ExitCode = Helpers.ExitCode.Success,
            AvailableFlats = availableFlats,
            VacantFlats = vacantFlats ?? [],
            Applications = applications,
            CurrentOccupancy = currentOccupancy,
            MoveOutRequests = moveOutRequests ?? []
        };

    public static OccupancyResult Fail(CommandResult error) =>
        new() { ExitCode = error.ExitCode, Message = error.Message };
}
