using System.ComponentModel.DataAnnotations;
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

        if (string.IsNullOrWhiteSpace(request.Email)
            || !new EmailAddressAttribute().IsValid(request.Email.Trim()))
        {
            return CommandResult.Invalid("A valid email is required.");
        }

        if (!PhoneNumber.HasTenDigits(request.Phone))
        {
            return CommandResult.Invalid("Phone number must be 10 digits.");
        }

        var passwordError = PasswordError(request.Password);
        if (passwordError != null)
        {
            return CommandResult.Invalid(passwordError);
        }

        return null;
    }

    public bool IsPasswordStrong(string password)
    {
        return PasswordError(password) == null;
    }

    public string? PasswordError(string password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < AuthLimits.MinimumPasswordLength)
        {
            return $"Password must be at least {AuthLimits.MinimumPasswordLength} characters.";
        }

        if (password.Length > AuthLimits.MaximumPasswordLength)
        {
            return $"Password must be no more than {AuthLimits.MaximumPasswordLength} characters.";
        }

        if (!Regex.IsMatch(password, "[A-Z]"))
        {
            return "Password must include at least one uppercase letter.";
        }

        if (!Regex.IsMatch(password, "[a-z]"))
        {
            return "Password must include at least one lowercase letter.";
        }

        if (!Regex.IsMatch(password, "[0-9]"))
        {
            return "Password must include at least one number.";
        }

        if (!password.Any(character => AuthLimits.PasswordSymbols.Contains(character)))
        {
            return $"Password must include at least one of {AuthLimits.PasswordSymbols}.";
        }

        return null;
    }
}
