using RentLine.Helpers;
using RentLine.Models;

namespace UnitTests;

[TestClass]
public sealed class UserQueryTests
{
    [TestMethod]
    public void GetUsers_Owner_ReturnsUsers()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.SignupAndVerify(fixture.TenantSignup());
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");

        var result = fixture.Users.GetUsers();

        Assert.AreEqual(ExitCode.Success, result.ExitCode);
        Assert.AreEqual(2, result.Users.Count);
    }

    [TestMethod]
    public void GetUsers_Manager_ReturnsUsers()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.SignupAndVerify(fixture.TenantSignup());
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.Users.ChangeRole("asha@example.com", "MANAGER");
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");

        var result = fixture.Users.GetUsers();

        Assert.AreEqual(ExitCode.Success, result.ExitCode);
        Assert.AreEqual(2, result.Users.Count);
    }

    [TestMethod]
    public void GetUsers_Tenant_IsRefused()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.SignupAndVerify(fixture.TenantSignup());
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");

        var result = fixture.Users.GetUsers();

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
    }

    [TestMethod]
    public void GetUser_Tenant_OwnAccount_ReturnsUser()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.SignupAndVerify(fixture.TenantSignup());
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        var tenant = fixture.UserRepository.GetByEmail("asha@example.com");

        var result = fixture.Users.GetUser(tenant!.Id);

        Assert.AreEqual(ExitCode.Success, result.ExitCode);
        Assert.AreEqual("asha@example.com", result.User?.Email);
    }

    [TestMethod]
    public void GetUser_Tenant_OtherAccount_IsRefused()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.SignupAndVerify(fixture.TenantSignup());
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        var owner = fixture.UserRepository.GetByEmail("owner@example.com");

        var result = fixture.Users.GetUser(owner!.Id);

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
    }

    [TestMethod]
    public void UpdateUser_OwnProfile_SavesModifiedBy()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        var owner = fixture.UserRepository.GetByEmail("owner@example.com");

        var result = fixture.Users.UpdateUser(owner!.Id, new UpdateProfileRequest
        {
            FirstName = "Riya",
            LastName = "Shah",
            Phone = "9000000001"
        });

        Assert.AreEqual(ExitCode.Success, result.ExitCode);
        var updated = fixture.UserRepository.GetByEmail("owner@example.com");
        Assert.AreEqual("9000000001", updated?.Phone);
        Assert.AreEqual("owner@example.com", updated?.ModifiedBy);
    }

    [TestMethod]
    public void UpdateUser_InvalidPhone_IsInvalid()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        var owner = fixture.UserRepository.GetByEmail("owner@example.com");

        var result = fixture.Users.UpdateUser(owner!.Id, new UpdateProfileRequest
        {
            FirstName = "Riya",
            LastName = "Shah",
            Phone = "123"
        });

        Assert.AreEqual(ExitCode.InvalidInput, result.ExitCode);
        Assert.AreEqual("9876543210", fixture.UserRepository.GetByEmail("owner@example.com")?.Phone);
    }

    [TestMethod]
    public void UpdateUser_NotLoggedIn_IsRefused()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        var owner = fixture.UserRepository.GetByEmail("owner@example.com");

        var result = fixture.Users.UpdateUser(owner!.Id, new UpdateProfileRequest
        {
            FirstName = "Riya",
            LastName = "Shah",
            Phone = "9000000001"
        });

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
    }
}
