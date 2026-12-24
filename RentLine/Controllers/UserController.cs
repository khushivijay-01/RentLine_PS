using RentLine.Helpers;
using RentLine.Models;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

public sealed class UserController
{
    private readonly IUserService _users;
    private readonly CommandReader _commands;
    private readonly TextPrompt _textPrompt;

    public UserController(IUserService users, CommandReader commands, TextPrompt textPrompt)
    {
        _users = users;
        _commands = commands;
        _textPrompt = textPrompt;
    }

    public int Run(string[] args)
    {
        if (args.Length < 2 || !string.Equals(args[1], "delete", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Usage: rentline user delete --email asha@example.com");
            return ExitCode.InvalidInput;
        }

        var key = _commands.GetValue(args, "--email") ?? _commands.GetValue(args, "--id");
        key = _textPrompt.Read("Email or user id: ", key);
        return Print(_users.DeleteUser(key));
    }

    private static int Print(CommandResult result)
    {
        Console.WriteLine(result.Message);
        return result.ExitCode;
    }
}