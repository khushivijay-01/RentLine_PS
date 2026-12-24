using RentLine.Helpers;
using RentLine.Models;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

public sealed class SignupController
{
    private readonly IAuthService _auth;
    private readonly CommandReader _commands;
    private readonly TextPrompt _textPrompt;
    private readonly PasswordPrompt _passwordPrompt;

    public SignupController(IAuthService auth, CommandReader commands, TextPrompt textPrompt, PasswordPrompt passwordPrompt)
    {
        _auth = auth;
        _commands = commands;
        _textPrompt = textPrompt;
        _passwordPrompt = passwordPrompt;
    }

    public int Run(string[] args)
    {
        var request = new SignupRequest
        {
            FirstName = _textPrompt.Read("First name: ", _commands.GetValue(args, "--first-name")),
            LastName = _textPrompt.Read("Last name: ", _commands.GetValue(args, "--last-name")),
            Email = _textPrompt.Read("Email: ", _commands.GetValue(args, "--email")),
            Phone = _textPrompt.Read("Phone: ", _commands.GetValue(args, "--phone")),
            Password = _passwordPrompt.Read("Password: ")
        };
        return Print(_auth.Signup(request));
    }

    private static int Print(CommandResult result)
    {
        Console.WriteLine(result.Message);
        return result.ExitCode;
    }
}
