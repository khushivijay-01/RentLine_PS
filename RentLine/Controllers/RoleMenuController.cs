using RentLine.Helpers;
using RentLine.Models;
using RentLine.Services.Interfaces;

namespace RentLine.Controllers;

public sealed class RoleMenuController
{
    private readonly IAuthService _auth;
    private readonly IUserService _users;
    private readonly IInviteService _invites;
    private readonly TextPrompt _textPrompt;

    public RoleMenuController(IAuthService auth, IUserService users, IInviteService invites, TextPrompt textPrompt)
    {
        _auth = auth;
        _users = users;
        _invites = invites;
        _textPrompt = textPrompt;
    }

    public void Run()
    {
        while (true)
        {
            var profile = _auth.GetCurrentProfile();
            if (profile == null)
            {
                Console.WriteLine("Log in to continue.");
                return;
            }

            PrintMenu(profile);
            var choice = _textPrompt.Read("Choose: ", null);
            if (choice == "0")
            {
                Console.WriteLine(_auth.Logout().Message);
                return;
            }

            HandleChoice(profile, choice);
        }
    }

    private void HandleChoice(ProfileView profile, string choice)
    {
        if (choice == "1")
        {
            PrintProfile(profile);
            return;
        }

        if (choice == "2" && CanChangeRole(profile.RoleId))
        {
            ChangeRole();
            return;
        }

        if (choice == "8" && profile.RoleId == RoleIds.Owner)
        {
            var key = _textPrompt.Read("Email or user id: ", null);
            Console.WriteLine(_users.DeleteUser(key).Message);
            return;
        }

        if (choice == "9" && profile.RoleId == RoleIds.Owner)
        {
            InviteUser();
            return;
        }

        if (choice == "7" && profile.RoleId == RoleIds.Manager)
        {
            InviteUser();
            return;
        }

        if (IsKnownFeature(profile.RoleId, choice))
        {
            Console.WriteLine("This feature is not built yet.");
            return;
        }

        Console.WriteLine("Choose a number from the menu.");
    }

    private void ChangeRole()
    {
        var email = _textPrompt.Read("Email: ", null);
        var role = _textPrompt.Read("Role (OWNER, MANAGER, TENANT, GUARD): ", null);
        Console.WriteLine(_users.ChangeRole(email, role).Message);
    }

    private void InviteUser()
    {
        var request = new InviteRequest
        {
            FirstName = _textPrompt.Read("First name: ", null),
            LastName = _textPrompt.Read("Last name: ", null),
            Email = _textPrompt.Read("Email: ", null),
            Phone = _textPrompt.Read("Phone (10 digits): ", null),
            Role = _textPrompt.Read("Role (OWNER, MANAGER, TENANT, GUARD): ", null)
        };
        Console.WriteLine(_invites.Invite(request).Message);
    }

    private static void PrintMenu(ProfileView profile)
    {
        Console.WriteLine();
        Console.WriteLine($"Logged in as {profile.FirstName} {profile.LastName} ({profile.RoleName})");
        Console.WriteLine("1. My profile");

        if (profile.RoleId == RoleIds.Owner)
        {
            Console.WriteLine("2. Change a role");
            Console.WriteLine("3. Building and flats");
            Console.WriteLine("4. Occupancy");
            Console.WriteLine("5. Approve move-in or move-out");
            Console.WriteLine("6. Complaints");
            Console.WriteLine("7. Payments and amounts");
            Console.WriteLine("8. Delete a user");
            Console.WriteLine("9. Invite a user");
        }
        else if (profile.RoleId == RoleIds.Manager)
        {
            Console.WriteLine("2. Change a role");
            Console.WriteLine("3. Who lives in each flat");
            Console.WriteLine("4. Request move-in or move-out");
            Console.WriteLine("5. Rent run and payments");
            Console.WriteLine("6. Assign a repair");
            Console.WriteLine("7. Invite a user");
        }
        else if (profile.RoleId == RoleIds.Tenant)
        {
            Console.WriteLine("2. My flat");
            Console.WriteLine("3. My statement");
            Console.WriteLine("4. Submit a complaint");
            Console.WriteLine("5. Approve a guest");
        }
        else
        {
            Console.WriteLine("2. Who lives in each flat");
            Console.WriteLine("3. Gate entries");
            Console.WriteLine("4. Check in a guest or worker");
        }

        Console.WriteLine("0. Logout");
    }

    private static void PrintProfile(ProfileView profile)
    {
        Console.WriteLine($"Name: {profile.FirstName} {profile.LastName}");
        Console.WriteLine($"Email: {profile.Email}");
        Console.WriteLine($"Phone: {profile.Phone}");
        Console.WriteLine($"Role: {profile.RoleName}");
    }

    private static bool CanChangeRole(int roleId) =>
        roleId is RoleIds.Owner or RoleIds.Manager;

    private static bool IsKnownFeature(int roleId, string choice)
    {
        if (roleId == RoleIds.Owner)
        {
            return choice is "3" or "4" or "5" or "6" or "7";
        }

        if (roleId == RoleIds.Manager)
        {
            return choice is "3" or "4" or "5" or "6";
        }

        if (roleId == RoleIds.Tenant)
        {
            return choice is "2" or "3" or "4" or "5";
        }

        return choice is "2" or "3" or "4";
    }
}
