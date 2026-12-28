namespace RentLine.Models;

public sealed class LedgerResult
{
    public int ExitCode { get; init; }
    public string Message { get; init; } = "";
    public IReadOnlyList<StayAccountView> Stays { get; init; } = [];
    public IReadOnlyList<LedgerLineView> Lines { get; init; } = [];

    public static LedgerResult Success(IReadOnlyList<StayAccountView> stays, IReadOnlyList<LedgerLineView> lines) =>
        new() { ExitCode = Helpers.ExitCode.Success, Stays = stays, Lines = lines };

    public static LedgerResult Fail(CommandResult error) =>
        new() { ExitCode = error.ExitCode, Message = error.Message };
}
