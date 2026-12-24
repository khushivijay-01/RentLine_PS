namespace RentLine.Models;

public sealed class GateQueryResult
{
    public int ExitCode { get; init; }
    public string Message { get; init; } = "";
    public IReadOnlyList<GateEntryView> Entries { get; init; } = [];
    public IReadOnlyList<GateEntryView> RecentCheckIns { get; init; } = [];

    public static GateQueryResult Success(IReadOnlyList<GateEntryView> entries, IReadOnlyList<GateEntryView>? recent = null) =>
        new() { ExitCode = Helpers.ExitCode.Success, Entries = entries, RecentCheckIns = recent ?? [] };

    public static GateQueryResult Fail(CommandResult error) =>
        new() { ExitCode = error.ExitCode, Message = error.Message };
}
