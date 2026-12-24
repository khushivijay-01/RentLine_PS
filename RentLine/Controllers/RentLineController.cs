using RentLine.Helpers;

namespace RentLine.Controllers;

public sealed class RentLineController
{
    private readonly InteractiveAppController _interactive;
    private readonly SignupController _signup;
    private readonly VerifyController _verify;
    private readonly LoginController _login;
    private readonly LogoutController _logout;
    private readonly RoleController _role;
    private readonly UserController _user;

    public RentLineController(
        InteractiveAppController interactive,
        SignupController signup,
        VerifyController verify,
        LoginController login,
        LogoutController logout,
        RoleController role,
        UserController user)
    {
        _interactive = interactive;
        _signup = signup;
        _verify = verify;
        _login = login;
        _logout = logout;
        _role = role;
        _user = user;
    }

    public int Run(string[] args)
    {
        if (args.Length == 0)
        {
            return _interactive.Run();
        }

        return args[0].ToLowerInvariant() switch
        {
            "signup" => _signup.Run(args),
            "verify" => _verify.Run(args),
            "login" => _login.Run(args),
            "logout" => _logout.Run(),
            "role" => _role.Run(args),
            "user" => _user.Run(args),
            _ => Unknown(args[0])
        };
    }

    private static int Unknown(string command)
    {
        Console.WriteLine($"Unknown command: {command}");
        return ExitCode.InvalidInput;
    }
}
