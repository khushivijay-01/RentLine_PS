using System.Globalization;
using System.Text.RegularExpressions;
using RentLine.Helpers;
using RentLine.Models;

namespace RentLine.Services;

public sealed class OccupancyValidator
{
    public CommandResult? ValidateApplication(OccupancyApplicationRequest request, DateTime utcNow)
    {
        if (request.FlatId <= 0) return CommandResult.Invalid("Choose a valid flat.");
        if (!TryDate(request.DateOfBirth, out var birthDate) || birthDate >= DateOnly.FromDateTime(utcNow))
            return CommandResult.Invalid("Enter a valid date of birth in YYYY-MM-DD format.");
        if (string.IsNullOrWhiteSpace(request.Address) || request.Address.Trim().Length > OccupancyLimits.MaximumNoteLength)
            return CommandResult.Invalid("Enter an address of no more than 500 characters.");
        if (string.IsNullOrWhiteSpace(request.EmergencyContactName) || request.EmergencyContactName.Trim().Length > OccupancyLimits.MaximumNameLength)
            return CommandResult.Invalid("Enter an emergency contact name of no more than 120 characters.");
        if (!PhoneNumber.HasTenDigits(request.EmergencyContactPhone.Trim()))
            return CommandResult.Invalid("Emergency contact phone must contain exactly 10 digits.");
        if (string.IsNullOrWhiteSpace(request.Occupation) || request.Occupation.Trim().Length > OccupancyLimits.MaximumNameLength)
            return CommandResult.Invalid("Enter an occupation of no more than 120 characters.");
        if (!TryStayDate(request.RequestedMoveIn, utcNow, out var requestedMoveIn, out var moveInDecided))
            return CommandResult.Invalid("Enter the requested move-in date, today or later, or mark it not decided.");
        if (!TryStayDate(request.NeededUntil, utcNow, out var neededUntil, out var untilDecided))
            return CommandResult.Invalid("Enter the date the flat is needed until, today or later, or mark it not decided.");
        if (moveInDecided && untilDecided && neededUntil < requestedMoveIn)
            return CommandResult.Invalid("Needed until must be on or after the requested move-in date.");
        if (request.Occupants == null) return CommandResult.Invalid("Check the other occupants list.");
        if (request.Occupants.Count > OccupancyLimits.MaximumOccupantCount)
            return CommandResult.Invalid("List no more than 10 other occupants.");
        if (request.Occupants.Any(IsInvalidOccupant))
            return CommandResult.Invalid("Check each other occupant's name, relationship, and age.");
        return ValidateStayDates(request.RequestedMoveIn, request.NeededUntil);
    }

    public CommandResult? ValidateIdentityNote(string? note)
    {
        if (string.IsNullOrWhiteSpace(note) || note.Trim().Length > OccupancyLimits.MaximumNoteLength)
            return CommandResult.Invalid("Add a brief identity-check note of no more than 500 characters.");
        if (ContainsAadhaarNumber(note))
            return CommandResult.Invalid("Do not enter an Aadhaar number in the identity-check note.");
        return null;
    }

    public CommandResult? ValidateDeclineReason(string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > OccupancyLimits.MaximumNoteLength)
            return CommandResult.Invalid("Add a decline reason of no more than 500 characters.");
        return null;
    }

    public CommandResult? ValidateDirectAssignment(DirectTenantAssignmentRequest request, DateTime utcNow)
    {
        if (request.FlatId <= 0) return CommandResult.Invalid("Choose a valid flat.");
        if (string.IsNullOrWhiteSpace(request.TenantEmail))
            return CommandResult.Invalid("Enter the tenant's verified account email.");
        if (!TryMoveInDate(request.MoveInDate, utcNow, out _))
            return MoveInDateError(request.MoveInDate, utcNow);
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > OccupancyLimits.MaximumNoteLength)
            return CommandResult.Invalid("Add a reason for bypassing the identity check.");
        if (ContainsAadhaarNumber(request.Reason))
            return CommandResult.Invalid("Do not enter an Aadhaar number in the assignment reason.");
        return null;
    }

    public CommandResult? ValidateMoveInDate(string? moveInDate, DateTime utcNow)
    {
        return TryMoveInDate(moveInDate, utcNow, out _) ? null : MoveInDateError(moveInDate, utcNow);
    }

    public CommandResult? ValidateMoveOutDate(string? moveOutDate, string stayMoveIn)
    {
        if (!TryDate(moveOutDate, out var parsed))
            return CommandResult.Invalid("Enter a valid move-out date.");
        if (TryDate(stayMoveIn, out var moveIn) && parsed < moveIn)
            return CommandResult.Invalid("The move-out date cannot be before the move-in date.");
        return null;
    }

    public CommandResult? RefuseFutureMoveOutApproval(string moveOutDate, DateTime utcNow)
    {
        if (!TryDate(moveOutDate, out var parsed))
            return CommandResult.Invalid("Enter a valid move-out date.");
        return parsed > DateOnly.FromDateTime(utcNow)
            ? CommandResult.Refused("Approve this move-out on or after the requested date.")
            : null;
    }

    public bool TryMoveInDate(string? value, DateTime utcNow, out DateOnly date)
    {
        if (!TryDate(value, out date)) return false;
        return date <= DateOnly.FromDateTime(utcNow);
    }

    public string FormatDate(DateOnly date) => date.ToString(OccupancyLimits.DateFormat, CultureInfo.InvariantCulture);

    public static bool TryDate(string? value, out DateOnly date)
    {
        return DateOnly.TryParseExact(value, OccupancyLimits.DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    private static bool TryStayDate(string? value, DateTime utcNow, out DateOnly date, out bool decided)
    {
        date = default;
        decided = false;
        var normalized = OccupancyLimits.NormalizeStayDate(value);
        if (normalized == OccupancyLimits.NotDecided) return true;
        decided = true;
        return TryDate(normalized, out date) && date >= DateOnly.FromDateTime(utcNow);
    }

    private static CommandResult MoveInDateError(string? moveInDate, DateTime utcNow)
    {
        if (!TryDate(moveInDate, out var parsed))
            return CommandResult.Invalid("Enter a valid move-in date.");
        if (parsed > DateOnly.FromDateTime(utcNow))
            return CommandResult.Invalid("Future move-in dates are not supported yet. Choose today or an earlier date.");
        return CommandResult.Invalid("Enter a valid move-in date.");
    }

    private static CommandResult? ValidateStayDates(string? requestedMoveIn, string? neededUntil)
    {
        var moveIn = OccupancyLimits.NormalizeStayDate(requestedMoveIn);
        var until = OccupancyLimits.NormalizeStayDate(neededUntil);
        if (moveIn.Length == 0 && until.Length == 0)
        {
            return null;
        }

        if (!IsStayDate(moveIn) || !IsStayDate(until))
        {
            return CommandResult.Invalid("Enter the requested move-in date and needed-until date, or choose not decided.");
        }

        if (moveIn != OccupancyLimits.StayDateNotDecided
            && until != OccupancyLimits.StayDateNotDecided
            && string.CompareOrdinal(until, moveIn) < 0)
        {
            return CommandResult.Invalid("Needed until must be on or after the requested move-in date.");
        }

        return null;
    }

    private static bool IsStayDate(string value)
    {
        return value == OccupancyLimits.StayDateNotDecided || TryDate(value, out _);
    }

    private static bool IsInvalidOccupant(OtherOccupantRequest occupant)
    {
        return string.IsNullOrWhiteSpace(occupant.Name) || occupant.Name.Trim().Length > OccupancyLimits.MaximumNameLength
            || string.IsNullOrWhiteSpace(occupant.Relationship) || occupant.Relationship.Trim().Length > OccupancyLimits.MaximumRelationshipLength
            || occupant.Age is < OccupancyLimits.MinimumOccupantAge or > OccupancyLimits.MaximumOccupantAge;
    }

    private static bool ContainsAadhaarNumber(string value) =>
        Regex.IsMatch(value, @"(?<!\d)(?:\d[\s-]?){11}\d(?!\d)");
}
