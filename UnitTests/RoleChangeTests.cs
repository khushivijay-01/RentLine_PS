using RentLine.Helpers;

namespace UnitTests;

[TestClass]
public sealed class RoleChangeTests
{
    [TestMethod]
    public void ChangeRole_Owner_CanAssignManager()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.SignupAndVerify(fixture.TenantSignup());
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");

        var result = fixture.Users.ChangeRole("asha@example.com", "MANAGER");

        Assert.AreEqual(ExitCode.Success, result.ExitCode);
        var owner = fixture.UserRepository.GetByEmail("owner@example.com");
        var manager = fixture.UserRepository.GetByEmail("asha@example.com");
        Assert.AreEqual(RoleIds.Manager, manager?.RoleId);
        Assert.AreEqual(owner?.Email, manager?.ModifiedBy);
    }

    [TestMethod]
    public void ChangeRole_Manager_CanAssignGuard()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.SignupAndVerify(fixture.TenantSignup());
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.Users.ChangeRole("asha@example.com", "MANAGER");
        fixture.Auth.Signup(new RentLine.Models.SignupRequest
        {
            FirstName = "Kiran",
            LastName = "Das",
            Email = "kiran@example.com",
            Phone = "9988776655",
            Password = "Pass1!abcdef"
        });
        fixture.Auth.Verify("kiran@example.com", fixture.Email.LastToken());
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");

        var result = fixture.Users.ChangeRole("kiran@example.com", "GUARD");

        Assert.AreEqual(ExitCode.Success, result.ExitCode);
        Assert.AreEqual(RoleIds.Guard, fixture.UserRepository.GetByEmail("kiran@example.com")?.RoleId);
    }

    [TestMethod]
    public void ChangeRole_Manager_CannotAssignOwner()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.SignupAndVerify(fixture.TenantSignup());
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.Users.ChangeRole("asha@example.com", "MANAGER");
        fixture.Auth.Signup(new RentLine.Models.SignupRequest
        {
            FirstName = "Kiran",
            LastName = "Das",
            Email = "kiran@example.com",
            Phone = "9988776655",
            Password = "Pass1!abcdef"
        });
        fixture.Auth.Verify("kiran@example.com", fixture.Email.LastToken());
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");

        var result = fixture.Users.ChangeRole("kiran@example.com", "OWNER");

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
    }

    [TestMethod]
    public void ChangeRole_Tenant_IsRefused()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.SignupAndVerify(fixture.TenantSignup());
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");

        var result = fixture.Users.ChangeRole("owner@example.com", "TENANT");

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
    }
}
