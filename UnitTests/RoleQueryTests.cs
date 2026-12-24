using RentLine.Helpers;

namespace UnitTests;

[TestClass]
public sealed class RoleQueryTests
{
    [TestMethod]
    public void GetRoles_LoggedIn_ReturnsFourRoles()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");

        var result = fixture.Roles.GetRoles();

        Assert.AreEqual(ExitCode.Success, result.ExitCode);
        Assert.AreEqual(4, result.Roles.Count);
    }

    [TestMethod]
    public void GetRoles_NotLoggedIn_IsRefused()
    {
        using var fixture = new AuthFixture();

        var result = fixture.Roles.GetRoles();

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
    }

    [TestMethod]
    public void CreateRole_LoggedIn_IsRefused()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");

        var result = fixture.Roles.CreateRole();

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
    }

    [TestMethod]
    public void DeleteRole_LoggedIn_IsRefused()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");

        var result = fixture.Roles.DeleteRole(RoleIds.Tenant);

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
        Assert.AreEqual(4, fixture.Roles.GetRoles().Roles.Count);
    }
}
