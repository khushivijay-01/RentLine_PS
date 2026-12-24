namespace RentLine.Models;

public sealed class ReceiptQueryResult
{
    public int ExitCode { get; init; }
    public string Message { get; init; } = "";
    public IReadOnlyList<PaymentReceiptView> Receipts { get; init; } = [];

    public static ReceiptQueryResult Success(IReadOnlyList<PaymentReceiptView> receipts) =>
        new() { ExitCode = Helpers.ExitCode.Success, Receipts = receipts };

    public static ReceiptQueryResult Fail(CommandResult error) =>
        new() { ExitCode = error.ExitCode, Message = error.Message };
}
