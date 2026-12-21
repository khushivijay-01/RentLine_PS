using System.Text.RegularExpressions;
using RentLine.Helpers;
using RentLine.Models;

namespace RentLine.Services;

public sealed class SignupValidator
{
    public CommandResult? Validate(SignupRequest request)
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

        if (!IsPasswordStrong(request.Password))
        {
            return CommandResult.Invalid(AuthLimits.PasswordRuleMessage);
        }

        return null;
    }

    public bool IsPasswordStrong(string password)
    {
        if (string.IsNullOrEmpty(password)
            || password.Length < AuthLimits.MinimumPasswordLength
            || password.Length > AuthLimits.MaximumPasswordLength)
        {
            return false;
        }

        return Regex.IsMatch(password, "[A-Z]")
            && Regex.IsMatch(password, "[a-z]")
            && Regex.IsMatch(password, "[0-9]")
            && password.Any(character => AuthLimits.PasswordSymbols.Contains(character));
    }
}