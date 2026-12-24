using RentLine.Helpers;
using RentLine.Models;

namespace RentLine.Services;

public sealed class InviteValidator
{
    public CommandResult? Validate(InviteRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FirstName) || string.IsNullOrWhiteSpace(request.LastName))
        {
            return CommandResult.Invalid("First name and last name are required.");
        }

        if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@'))
        {
            return CommandResult.Invalid("A valid email is required.");
        }

        if (!PhoneNumber.HasTenDigits(request.Phone))
        {
            return CommandResult.Invalid("Phone number must be 10 digits.");
        }

        if (string.IsNullOrWhiteSpace(request.Role))
        {
            return CommandResult.Invalid("Role is required.");
        }

        return null;
    }
}
