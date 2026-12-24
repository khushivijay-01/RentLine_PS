using RentLine.Helpers;
using RentLine.Models;

namespace RentLine.Services;

public sealed class BuildingValidator
{
    public CommandResult? Validate(BuildingRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return CommandResult.Invalid("Building name is required.");
        if (request.Name.Trim().Length > BuildingLimits.MaximumNameLength) return CommandResult.Invalid("Building name cannot exceed 100 characters.");
        if (string.IsNullOrWhiteSpace(request.TimeZone)) return CommandResult.Invalid("Time zone is required.");
        if (request.TimeZone.Trim().Length > BuildingLimits.MaximumTimeZoneLength) return CommandResult.Invalid("Time zone cannot exceed 100 characters.");
        if (!BuildingBillingCalendar.IsValidTimeZone(request.TimeZone.Trim())) return CommandResult.Invalid("Enter a valid time zone identifier.");
        if (request.DueDay < BuildingLimits.MinimumDueDay || request.DueDay > BuildingLimits.MaximumDueDay)
            return CommandResult.Invalid("Due day must be between 1 and 28.");
        if (request.GraceDays < BuildingLimits.MinimumGraceDays || request.GraceDays > BuildingLimits.MaximumGraceDays)
            return CommandResult.Invalid("Grace days must be between 0 and 30.");
        if (request.FeeType is not (BuildingLimits.FeeTypeFixed or BuildingLimits.FeeTypePercent))
            return CommandResult.Invalid("Fee type must be FIXED or PERCENT.");
        if (request.FeeAmount <= 0) return CommandResult.Invalid("Late fee must be greater than zero.");
        if (request.FeeType == BuildingLimits.FeeTypePercent && request.FeeAmount > BuildingLimits.MaximumPercentFee)
            return CommandResult.Invalid("Percentage late fee cannot be greater than 100.");
        return null;
    }

    public CommandResult? Validate(FlatRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Floor)) return CommandResult.Invalid("Floor is required.");
        if (request.Floor.Trim().Length > BuildingLimits.MaximumFlatFieldLength) return CommandResult.Invalid("Floor cannot exceed 32 characters.");
        if (string.IsNullOrWhiteSpace(request.Number)) return CommandResult.Invalid("Flat number is required.");
        if (request.MonthlyRent <= 0) return CommandResult.Invalid("Monthly rent must be greater than zero.");
        if (request.Number.Trim().Length > BuildingLimits.MaximumFlatFieldLength) return CommandResult.Invalid("Flat number cannot exceed 32 characters.");
        if (request.Furnishing is not (BuildingLimits.FlatUnfurnished or BuildingLimits.FlatSemiFurnished or BuildingLimits.FlatFullyFurnished))
            return CommandResult.Invalid("Choose a valid furnishing type.");
        if ((request.Description?.Length ?? 0) > BuildingLimits.MaximumFlatDescriptionLength)
            return CommandResult.Invalid($"Flat description cannot exceed {BuildingLimits.MaximumFlatDescriptionLength} characters.");
        return null;
    }
}
