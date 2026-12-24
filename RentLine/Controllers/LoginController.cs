using RentLine.Helpers;
using RentLine.Models;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

public sealed class LoginController
{
    private readonly IAuthService _auth;
    private readonly CommandReader _commands;
    private readonly TextPrompt _textPrompt;
    private readonly PasswordPrompt _passwordPrompt;

    public LoginController(IAuthService auth, CommandReader commands, TextPrompt textPrompt, PasswordPrompt passwordPrompt)
    {
        _auth = auth;
        _commands = commands;
        _textPrompt = textPrompt;
        _passwordPrompt = passwordPrompt;
    }

    public int Run(string[] args)
    {
        var email = _textPrompt.Read("Email: ", _commands.GetValue(args, "--email"));
        var password = _passwordPrompt.Read("Password: ");
        return Print(_auth.Login(email, password));
    }

    private static int Print(CommandResult result)
    {
        Console.WriteLine(result.Message);
        return result.ExitCode;
    }
}
