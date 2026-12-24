namespace RentLine.Models;

public sealed class GuestQueryResult
{
    public int ExitCode { get; init; }
    public string Message { get; init; } = "";
    public IReadOnlyList<GuestApprovalView> Guests { get; init; } = [];

    public static GuestQueryResult Success(IReadOnlyList<GuestApprovalView> guests) =>
        new() { ExitCode = Helpers.ExitCode.Success, Guests = guests };

    public static GuestQueryResult Fail(CommandResult error) =>
        new() { ExitCode = error.ExitCode, Message = error.Message };
}
