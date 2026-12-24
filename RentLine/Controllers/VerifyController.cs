using RentLine.Helpers;
using RentLine.Models;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

public sealed class VerifyController
{
    private readonly IAuthService _auth;
    private readonly CommandReader _commands;
    private readonly TextPrompt _textPrompt;

    public VerifyController(IAuthService auth, CommandReader commands, TextPrompt textPrompt)
    {
        _auth = auth;
        _commands = commands;
        _textPrompt = textPrompt;
    }

    public int Run(string[] args)
    {
        var email = _textPrompt.Read("Email: ", _commands.GetValue(args, "--email"));
        if (_commands.HasFlag(args, "resend"))
        {
            return Print(_auth.ResendVerification(email));
        }

        var token = _textPrompt.Read("Verification code: ", _commands.GetValue(args, "--token"));
        return Print(_auth.Verify(email, token));
    }

    private static int Print(CommandResult result)
    {
        Console.WriteLine(result.Message);
        return result.ExitCode;
    }
}
