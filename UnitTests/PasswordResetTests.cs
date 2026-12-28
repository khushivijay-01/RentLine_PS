using RentLine.Helpers;

namespace UnitTests;

[TestClass]
public sealed class PasswordResetTests
{
    [TestMethod]
    public void RequestPasswordReset_UnknownEmail_StillSucceeds()
    {
        using var fixture = new AuthFixture();

        var result = fixture.Auth.RequestPasswordReset("missing@example.com");

        Assert.AreEqual(ExitCode.Success, result.ExitCode);
        Assert.AreEqual(0, fixture.Email.Sent.Count);
    }

    [TestMethod]
    public void RequestPasswordReset_VerifiedUser_SendsCode()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());

        var result = fixture.Auth.RequestPasswordReset("owner@example.com");

        Assert.AreEqual(ExitCode.Success, result.ExitCode);
        Assert.AreEqual(1, fixture.Email.Sent.Count(email => email.Subject.Contains("password", StringComparison.OrdinalIgnoreCase)));
    }

    [TestMethod]
    public void ExchangeResetCode_ValidCode_ReturnsToken()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.Auth.RequestPasswordReset("owner@example.com");
        var code = ResetCode(fixture.Email.Sent[^1].Body);

        var result = fixture.Auth.ExchangeResetCode("owner@example.com", code);

        Assert.AreEqual(ExitCode.Success, result.Result.ExitCode);
        Assert.IsFalse(string.IsNullOrWhiteSpace(result.Login?.Token));
    }

    [TestMethod]
    public void SetPassword_AfterReset_ChangesPassword()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.Auth.RequestPasswordReset("owner@example.com");
        var code = ResetCode(fixture.Email.Sent[^1].Body);
        fixture.Auth.ExchangeResetCode("owner@example.com", code);
        fixture.Become("owner@example.com");

        var result = fixture.Auth.SetPassword("NewPass1!abcd");

        Assert.AreEqual(ExitCode.Success, result.ExitCode);
        fixture.Auth.Logout();
        var login = fixture.Auth.Login("owner@example.com", "NewPass1!abcd");
        Assert.AreEqual(ExitCode.Success, login.ExitCode);
    }

    [TestMethod]
    public void LoginForApi_VerifiedUser_ReturnsJwt()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());

        var result = fixture.Auth.LoginForApi("owner@example.com", "Pass1!abcdef");

        Assert.AreEqual(ExitCode.Success, result.Result.ExitCode);
        Assert.IsFalse(string.IsNullOrWhiteSpace(result.Login?.Token));
        Assert.AreEqual(RoleNames.Owner, result.Login?.Role);
    }

    [TestMethod]
    public void LoginForApi_WrongPassword_ReturnsInvalidInput()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());

        var result = fixture.Auth.LoginForApi("owner@example.com", "WrongPass1!");

        Assert.AreEqual(ExitCode.InvalidInput, result.Result.ExitCode);
        Assert.IsNull(result.Login);
    }

    [TestMethod]
    public void ExchangeResetCode_WrongCode_ReturnsInvalidInput()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.Auth.RequestPasswordReset("owner@example.com");

        var result = fixture.Auth.ExchangeResetCode("owner@example.com", "WRONGCODE");

        Assert.AreEqual(ExitCode.InvalidInput, result.Result.ExitCode);
        Assert.IsNull(result.Login);
    }

    [TestMethod]
    public void ExchangeResetCode_ExpiredCode_ReturnsInvalidInput()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.Auth.RequestPasswordReset("owner@example.com");
        var code = ResetCode(fixture.Email.Sent[^1].Body);
        fixture.Clock.UtcNow = fixture.Clock.UtcNow.AddMinutes(16);

        var result = fixture.Auth.ExchangeResetCode("owner@example.com", code);

        Assert.AreEqual(ExitCode.InvalidInput, result.Result.ExitCode);
    }

    [TestMethod]
    public void SetPassword_WeakPassword_ReturnsInvalidInput()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.Auth.RequestPasswordReset("owner@example.com");
        var code = ResetCode(fixture.Email.Sent[^1].Body);
        fixture.Auth.ExchangeResetCode("owner@example.com", code);
        fixture.Become("owner@example.com");

        var result = fixture.Auth.SetPassword("short");

        Assert.AreEqual(ExitCode.InvalidInput, result.ExitCode);
    }

    [TestMethod]
    public void Refresh_ValidToken_ReturnsJwt()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        var login = fixture.Auth.LoginForApi("owner@example.com", "Pass1!abcdef");

        var result = fixture.Auth.Refresh("owner@example.com", login.Login!.RefreshToken);

        Assert.AreEqual(ExitCode.Success, result.Result.ExitCode);
        Assert.IsFalse(string.IsNullOrWhiteSpace(result.Login?.Token));
    }

    private static string ResetCode(string body)
    {
        const string marker = "password reset code is ";
        var start = body.IndexOf(marker, StringComparison.Ordinal) + marker.Length;
        var end = body.IndexOf('.', start);
        return body[start..end];
    }
}
