using RentLine.Helpers;
using RentLine.Models;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

public sealed class RoleController
{
    private readonly IUserService _users;
    private readonly CommandReader _commands;
    private readonly TextPrompt _textPrompt;

    public RoleController(IUserService users, CommandReader commands, TextPrompt textPrompt)
    {
        _users = users;
        _commands = commands;
        _textPrompt = textPrompt;
    }

    public int Run(string[] args)
    {
        if (args.Length < 2 || !string.Equals(args[1], "change", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Usage: rentline role change --email asha@example.com --role MANAGER");
            return Helpers.ExitCode.InvalidInput;
        }

        var email = _textPrompt.Read("Email: ", _commands.GetValue(args, "--email"));
        var role = _textPrompt.Read("Role: ", _commands.GetValue(args, "--role"));
        return Print(_users.ChangeRole(email, role));
    }

    private static int Print(CommandResult result)
    {
        Console.WriteLine(result.Message);
        return result.ExitCode;
    }
}
