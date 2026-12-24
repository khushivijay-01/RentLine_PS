using System.Globalization;
using RentLine.Helpers;
using RentLine.Models;

namespace RentLine.Services;

public sealed class LedgerValidator
{
    public CommandResult? ValidatePeriod(string period)
    {
        return DateTime.TryParseExact(period, LedgerLimits.PeriodFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
            ? null
            : CommandResult.Invalid("Enter the rent period as YYYY-MM.");
    }

    public CommandResult? ValidateDate(string date, DateTime today)
    {
        if (!DateTime.TryParseExact(date, LedgerLimits.DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            return CommandResult.Invalid("Enter a valid date.");
        return parsed.Date > today.Date ? CommandResult.Invalid("A future date is not supported.") : null;
    }

    public CommandResult? ValidatePayment(PaymentRequest request, DateTime today)
    {
        if (request.FlatId <= 0) return CommandResult.Invalid("Choose a flat.");
        if (request.Amount <= 0) return CommandResult.Invalid("A payment must be greater than zero.");
        var date = ValidateDate(request.Date, today);
        if (date != null) return date;
        var method = request.Method.Trim().ToUpperInvariant();
        if (!PaymentMethods.IsAllowed(method))
            return CommandResult.Invalid("Choose cash, UPI, debit card, credit card, or other.");
        if (string.IsNullOrWhiteSpace(request.Reference) || request.Reference.Trim().Length > LedgerLimits.MaximumReferenceLength)
            return CommandResult.Invalid("Enter the office receipt number.");
        if (!string.IsNullOrWhiteSpace(request.Reason) && request.Reason.Trim().Length > LedgerLimits.MaximumReasonLength)
            return CommandResult.Invalid("The payment reason is too long.");
        if (!string.IsNullOrWhiteSpace(request.Key) && request.Key.Trim().Length > LedgerLimits.MaximumKeyLength)
            return CommandResult.Invalid("The payment key is too long.");
        return null;
    }

    public CommandResult? ValidateDeposit(DepositRequest request, DateTime today)
    {
        if (request.FlatId <= 0) return CommandResult.Invalid("Choose a flat.");
        if (request.Amount <= 0) return CommandResult.Invalid("A deposit must be greater than zero.");
        return ValidateDate(request.Date, today);
    }

    public CommandResult? ValidateAdjustment(AdjustmentRequest request)
    {
        if (request.FlatId <= 0) return CommandResult.Invalid("Choose a flat.");
        if (request.Amount == 0) return CommandResult.Invalid("An adjustment amount cannot be zero.");
        if (string.IsNullOrWhiteSpace(request.Reason)) return CommandResult.Invalid("An adjustment requires a reason.");
        return request.Reason.Trim().Length > LedgerLimits.MaximumReasonLength
            ? CommandResult.Invalid("The adjustment reason is too long.")
            : null;
    }
}
