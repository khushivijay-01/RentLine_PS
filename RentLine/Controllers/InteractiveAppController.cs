using RentLine.Helpers;
using RentLine.Models;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

public sealed class InteractiveAppController
{
    private readonly IAuthService _auth;
    private readonly IUserService _users;
    private readonly RoleMenuController _roleMenu;
    private readonly TextPrompt _textPrompt;
    private readonly PasswordPrompt _passwordPrompt;
    private readonly string _outboxPath;

    public InteractiveAppController(
        IAuthService auth,
        IUserService users,
        RoleMenuController roleMenu,
        TextPrompt textPrompt,
        PasswordPrompt passwordPrompt,
        string outboxPath)
    {
        _auth = auth;
        _users = users;
        _roleMenu = roleMenu;
        _textPrompt = textPrompt;
        _passwordPrompt = passwordPrompt;
        _outboxPath = outboxPath;
    }

    public int Run()
    {
        Console.WriteLine("Welcome to RentLine");
        if (_auth.GetCurrentProfile() != null)
        {
            _roleMenu.Run();
        }

        while (true)
        {
            PrintMainMenu();
            var choice = _textPrompt.Read("Choose: ", null);
            if (choice == "1")
            {
                Signup();
                continue;
            }

            if (choice == "2")
            {
                Login();
                continue;
            }

            if (choice == "3")
            {
                Verify();
                continue;
            }

            if (choice == "4")
            {
                DeleteAccount();
                continue;
            }

            if (choice == "5")
            {
                Console.WriteLine("Goodbye.");
                return ExitCode.Success;
            }

            Console.WriteLine("Choose 1, 2, 3, 4, or 5.");
        }
    }

    private void Signup()
    {
        var request = new SignupRequest
        {
            FirstName = _textPrompt.Read("First name: ", null),
            LastName = _textPrompt.Read("Last name: ", null),
            Email = _textPrompt.Read("Email: ", null),
            Phone = _textPrompt.Read("Phone (10 digits): ", null),
            Password = _passwordPrompt.Read("Password (at least 12, upper, lower, number, @$!#%*?&): ")
        };
        var result = _auth.Signup(request);
        Console.WriteLine(result.Message);
        if (result.ExitCode != ExitCode.Success)
        {
            return;
        }

        Console.WriteLine($"Copy the verification code from {_outboxPath}");
        VerifyEmail(request.Email);
    }

    private void Login()
    {
        var email = _textPrompt.Read("Email: ", null);
        var password = _passwordPrompt.Read("Password: ");
        var result = _auth.Login(email, password);
        Console.WriteLine(result.Message);
        if (result.ExitCode == ExitCode.Success)
        {
            _roleMenu.Run();
        }
    }

    private void Verify()
    {
        var email = _textPrompt.Read("Email: ", null);
        VerifyEmail(email);
    }

    private void VerifyEmail(string email)
    {
        var token = _textPrompt.Read("Verification code: ", null);
        Console.WriteLine(_auth.Verify(email, token).Message);
    }

    private static void PrintMainMenu()
    {
        Console.WriteLine();
        Console.WriteLine("1. Sign up");
        Console.WriteLine("2. Log in");
        Console.WriteLine("3. Verify email");
        Console.WriteLine("4. Delete an account");
        Console.WriteLine("5. Exit");
    }

    private void DeleteAccount()
    {
        var key = _textPrompt.Read("Email or user id: ", null);
        Console.WriteLine(_users.DeleteUser(key).Message);
    }
}
