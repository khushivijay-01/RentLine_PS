using RentLine.Helpers;
using RentLine.Models;

namespace UnitTests;

[TestClass]
public sealed class AuthTests
{
    [TestMethod]
    public void Signup_FirstAccount_CreatesUnverifiedOwner()
    {
        using var fixture = new AuthFixture();

        var result = fixture.Auth.Signup(fixture.OwnerSignup());

        Assert.AreEqual(ExitCode.Success, result.ExitCode);
        var user = fixture.UserRepository.GetByEmail("owner@example.com");
        Assert.IsNotNull(user);
        Assert.AreEqual(RoleIds.Owner, user.RoleId);
        Assert.IsFalse(user.Verified);
        Assert.AreEqual(user.Email, user.CreatedBy);
        Assert.AreEqual(user.Email, user.ModifiedBy);
        Assert.AreEqual(1, fixture.Email.Sent.Count);
    }

    [TestMethod]
    public void Signup_SecondAccount_CreatesUnverifiedTenant()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());

        var result = fixture.Auth.Signup(fixture.TenantSignup());

        Assert.AreEqual(ExitCode.Success, result.ExitCode);
        var user = fixture.UserRepository.GetByEmail("asha@example.com");
        Assert.IsNotNull(user);
        Assert.AreEqual(RoleIds.Tenant, user.RoleId);
        Assert.IsFalse(user.Verified);
    }

    [TestMethod]
    public void Signup_MissingPhone_ReturnsInvalidInput()
    {
        using var fixture = new AuthFixture();
        var request = new SignupRequest
        {
            FirstName = "Asha",
            LastName = "Menon",
            Email = "asha@example.com",
            Phone = "123",
            Password = "Pass1!abcdef"
        };

        var result = fixture.Auth.Signup(request);

        Assert.AreEqual(ExitCode.InvalidInput, result.ExitCode);
    }

    [TestMethod]
    public void Signup_WeakPassword_ReturnsInvalidInput()
    {
        using var fixture = new AuthFixture();
        var request = new SignupRequest
        {
            FirstName = "Asha",
            LastName = "Menon",
            Email = "asha@example.com",
            Phone = "9123456780",
            Password = "password"
        };

        var result = fixture.Auth.Signup(request);

        Assert.AreEqual(ExitCode.InvalidInput, result.ExitCode);
    }

    [TestMethod]
    public void Login_UnverifiedAccount_IsRefused()
    {
        using var fixture = new AuthFixture();
        fixture.Auth.Signup(fixture.OwnerSignup());

        var result = fixture.Auth.Login("owner@example.com", "Pass1!abcdef");

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
    }

    [TestMethod]
    public void Verify_ValidCode_AllowsLogin()
    {
        using var fixture = new AuthFixture();
        fixture.Auth.Signup(fixture.OwnerSignup());
        var token = fixture.Email.LastToken();

        var verify = fixture.Auth.Verify("owner@example.com", token);
        var login = fixture.Auth.Login("owner@example.com", "Pass1!abcdef");

        Assert.AreEqual(ExitCode.Success, verify.ExitCode);
        Assert.AreEqual(ExitCode.Success, login.ExitCode);
        Assert.AreEqual(RoleNames.Owner, login.Message);
        Assert.IsTrue(fixture.Email.Sent.Any(mail => mail.Subject.Contains("verified")));
        Assert.IsTrue(fixture.Email.Sent.Any(mail => mail.Subject.Contains("logged in")));
    }

    [TestMethod]
    public void Login_WrongPassword_ReturnsInvalidInput()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());

        var result = fixture.Auth.Login("owner@example.com", "WrongPass");

        Assert.AreEqual(ExitCode.InvalidInput, result.ExitCode);
    }

    [TestMethod]
    public void Verify_ExpiredCode_ReturnsInvalidInput()
    {
        using var fixture = new AuthFixture();
        fixture.Auth.Signup(fixture.OwnerSignup());
        var token = fixture.Email.LastToken();
        fixture.Clock.UtcNow = fixture.Clock.UtcNow.AddHours(25);

        var result = fixture.Auth.Verify("owner@example.com", token);

        Assert.AreEqual(ExitCode.InvalidInput, result.ExitCode);
    }
}
