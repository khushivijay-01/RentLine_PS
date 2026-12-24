using RentLine.Helpers;
using RentLine.Models;

namespace UnitTests;

[TestClass]
public sealed class BuildingStaffTests
{
    [TestMethod]
    public void AssignStaff_OnlyVerifiedManagerOrGuard_CanBeAssignedOnce()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.SignupAndVerify(new SignupRequest
        {
            FirstName = "Mina",
            LastName = "Patel",
            Email = "manager@example.com",
            Phone = "9123456780",
            Password = "Pass1!abcdef"
        });
        fixture.SignupAndVerify(new SignupRequest
        {
            FirstName = "Dev",
            LastName = "Rao",
            Email = "guard@example.com",
            Phone = "9987654321",
            Password = "Pass1!abcdef"
        });
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.Roles.ChangeRole("manager@example.com", RoleNames.Manager);
        fixture.Roles.ChangeRole("guard@example.com", RoleNames.Guard);
        fixture.Building.CreateBuilding(BuildingRequest());

        var first = fixture.BuildingStaff.AssignStaff(new BuildingStaffRequest { Email = "MANAGER@example.com" });
        var duplicate = fixture.BuildingStaff.AssignStaff(new BuildingStaffRequest { Email = "manager@example.com" });
        var guard = fixture.BuildingStaff.AssignStaff(new BuildingStaffRequest { Email = "guard@example.com" });
        var staff = fixture.BuildingStaff.GetStaff();

        Assert.AreEqual(ExitCode.Success, first.ExitCode);
        Assert.AreEqual(ExitCode.InvalidInput, duplicate.ExitCode);
        Assert.AreEqual(ExitCode.Success, guard.ExitCode);
        Assert.AreEqual(2, staff.Staff.Count);
        Assert.AreEqual("MANAGER", staff.Staff[0].RoleName);
        Assert.AreEqual("GUARD", staff.Staff[1].RoleName);
    }

    [TestMethod]
    public void AssignStaff_RejectsTenantAndUnverifiedAccounts()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.SignupAndVerify(fixture.TenantSignup());
        fixture.Auth.Signup(new SignupRequest
        {
            FirstName = "Pending",
            LastName = "User",
            Email = "pending@example.com",
            Phone = "9987654321",
            Password = "Pass1!abcdef"
        });
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.Building.CreateBuilding(BuildingRequest());

        var tenant = fixture.BuildingStaff.AssignStaff(new BuildingStaffRequest { Email = "asha@example.com" });
        var unverified = fixture.BuildingStaff.AssignStaff(new BuildingStaffRequest { Email = "pending@example.com" });

        Assert.AreEqual(ExitCode.InvalidInput, tenant.ExitCode);
        Assert.AreEqual(ExitCode.InvalidInput, unverified.ExitCode);
    }

    [TestMethod]
    public void BuildingStaffManagement_IsOwnerOnly_AndCanRemoveAssignment()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.SignupAndVerify(fixture.TenantSignup());
        fixture.SignupAndVerify(new SignupRequest
        {
            FirstName = "Mina",
            LastName = "Patel",
            Email = "manager@example.com",
            Phone = "9123456780",
            Password = "Pass1!abcdef"
        });
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.Roles.ChangeRole("manager@example.com", RoleNames.Manager);
        fixture.Building.CreateBuilding(BuildingRequest());
        fixture.BuildingStaff.AssignStaff(new BuildingStaffRequest { Email = "manager@example.com" });
        var managerId = fixture.UserRepository.GetByEmail("manager@example.com")!.Id;

        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        var refused = fixture.BuildingStaff.GetStaff();
        Assert.AreEqual(ExitCode.Refused, refused.ExitCode);

        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        var removed = fixture.BuildingStaff.RemoveStaff(managerId);
        var staff = fixture.BuildingStaff.GetStaff();

        Assert.AreEqual(ExitCode.Success, removed.ExitCode);
        Assert.AreEqual(0, staff.Staff.Count);
    }

    private static BuildingRequest BuildingRequest() => new()
    {
        Name = "Lakeview Residency",
        TimeZone = "Asia/Kolkata",
        DueDay = 5,
        GraceDays = 3,
        FeeType = "FIXED",
        FeeAmount = 500
    };
}
