namespace RentLine.Models;

public sealed class PaymentReceiptView
{
    public int Id { get; init; }
    public string ReceiptNumber { get; init; } = "";
    public string FlatNumber { get; init; } = "";
    public decimal Amount { get; init; }
    public string Method { get; init; } = "";
    public string Reference { get; init; } = "";
    public string PaidOn { get; init; } = "";
    public decimal RemainingBalance { get; init; }
    public string Message { get; init; } = "";
    public int ExitCode { get; init; }

    public static PaymentReceiptView Fail(CommandResult error) =>
        new() { ExitCode = error.ExitCode, Message = error.Message };
}
