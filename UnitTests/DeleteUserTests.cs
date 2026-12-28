using RentLine.Helpers;

namespace UnitTests;

[TestClass]
public sealed class DeleteUserTests
{
    [TestMethod]
    public void DeleteUser_UnverifiedAccount_ByOwner_RemovesUser()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.Auth.Signup(fixture.TenantSignup());
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");

        var result = fixture.Users.DeleteUser("asha@example.com");

        Assert.AreEqual(ExitCode.Success, result.ExitCode);
        Assert.IsNull(fixture.UserRepository.GetByEmail("asha@example.com"));
    }

    [TestMethod]
    public void DeleteUser_UnverifiedAccount_WithoutLogin_IsRefused()
    {
        using var fixture = new AuthFixture();
        fixture.Auth.Signup(fixture.OwnerSignup());

        var result = fixture.Users.DeleteUser("owner@example.com");

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
        Assert.IsNotNull(fixture.UserRepository.GetByEmail("owner@example.com"));
    }

    [TestMethod]
    public void DeleteUser_VerifiedTenant_ByOwner_RemovesUser()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.SignupAndVerify(fixture.TenantSignup());
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        var tenant = fixture.UserRepository.GetByEmail("asha@example.com");

        var result = fixture.Users.DeleteUser(tenant!.Id.ToString());

        Assert.AreEqual(ExitCode.Success, result.ExitCode);
        Assert.IsNull(fixture.UserRepository.GetByEmail("asha@example.com"));
    }

    [TestMethod]
    public void DeleteUser_LastVerifiedOwner_IsRefused()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");

        var result = fixture.Users.DeleteUser("owner@example.com");

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
        Assert.IsNotNull(fixture.UserRepository.GetByEmail("owner@example.com"));
    }

    [TestMethod]
    public void DeleteUser_VerifiedAccount_WithoutOwnerLogin_IsRefused()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.SignupAndVerify(fixture.TenantSignup());

        var result = fixture.Users.DeleteUser("asha@example.com");

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
    }
}
