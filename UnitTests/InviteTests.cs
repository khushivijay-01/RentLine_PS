using RentLine.Helpers;
using RentLine.Models;

namespace UnitTests;

[TestClass]
public sealed class InviteTests
{
    [TestMethod]
    public void Invite_Owner_CreatesUnverifiedUser()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");

        var result = fixture.Invites.Invite(TenantInvite());

        Assert.AreEqual(ExitCode.Success, result.ExitCode);
        var invited = fixture.UserRepository.GetByEmail("kiran@example.com");
        Assert.IsNotNull(invited);
        Assert.IsFalse(invited.Verified);
        Assert.AreEqual(RoleIds.Tenant, invited.RoleId);
        Assert.AreEqual("owner@example.com", invited.CreatedBy);
    }

    [TestMethod]
    public void Invite_Tenant_IsRefused()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.SignupAndVerify(fixture.TenantSignup());
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");

        var result = fixture.Invites.Invite(TenantInvite());

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
        Assert.IsNull(fixture.UserRepository.GetByEmail("kiran@example.com"));
    }

    [TestMethod]
    public void AcceptInvite_ValidCode_AllowsPasswordThenLogin()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.Invites.Invite(TenantInvite());
        var code = fixture.Email.LastInviteCode();

        var accepted = fixture.Auth.AcceptInvite("kiran@example.com", code);
        fixture.Become("kiran@example.com");
        var password = fixture.Auth.SetPassword("Pass1!abcdef");
        fixture.Auth.Logout();
        var login = fixture.Auth.Login("kiran@example.com", "Pass1!abcdef");

        Assert.AreEqual(ExitCode.Success, accepted.Result.ExitCode);
        Assert.AreEqual(ExitCode.Success, password.ExitCode);
        Assert.AreEqual(ExitCode.Success, login.ExitCode);
    }

    [TestMethod]
    public void AcceptInvite_WrongCode_IsInvalid()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.Invites.Invite(TenantInvite());

        var result = fixture.Auth.AcceptInvite("kiran@example.com", "WRONGCODE");

        Assert.AreEqual(ExitCode.InvalidInput, result.Result.ExitCode);
    }

    private static InviteRequest TenantInvite() =>
        new()
        {
            FirstName = "Kiran",
            LastName = "Das",
            Email = "kiran@example.com",
            Phone = "9988776655",
            Role = "TENANT"
        };
}
