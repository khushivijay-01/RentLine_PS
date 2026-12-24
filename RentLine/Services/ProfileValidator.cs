using RentLine.Helpers;
using RentLine.Models;

namespace RentLine.Services;

public sealed class ProfileValidator
{
    public CommandResult? Validate(UpdateProfileRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FirstName) || string.IsNullOrWhiteSpace(request.LastName))
        {
            return CommandResult.Invalid("First name and last name are required.");
        }

        if (!PhoneNumber.HasTenDigits(request.Phone))
        {
            return CommandResult.Invalid("Phone number must be 10 digits.");
        }

        return null;
    }
}
