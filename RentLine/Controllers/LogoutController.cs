using RentLine.Models;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

public sealed class LogoutController
{
    private readonly IAuthService _auth;

    public LogoutController(IAuthService auth)
    {
        _auth = auth;
    }

    public int Run()
    {
        return Print(_auth.Logout());
    }

    private static int Print(CommandResult result)
    {
        Console.WriteLine(result.Message);
        return result.ExitCode;
    }
}
