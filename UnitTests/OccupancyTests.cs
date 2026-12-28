using RentLine.Helpers;
using RentLine.Models;
using System.Text.Json;

namespace UnitTests;

[TestClass]
public sealed class OccupancyTests
{
    [TestMethod]
    public void TenantApplication_RequiresManualIdentityCheck_ThenOwnerApprovalCreatesStay()
    {
        using var fixture = CreateOwnerAndTenant();
        CreateBuildingAndFlat(fixture);
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");

        var available = fixture.Occupancy.Get();
        var submitted = fixture.Occupancy.SubmitApplication(ApplicationRequest());

        Assert.AreEqual(1, available.AvailableFlats.Count);
        Assert.AreEqual(ExitCode.Success, submitted.ExitCode);

        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        var application = fixture.Occupancy.Get().Applications.Single();
        var unverifiedApproval = fixture.Occupancy.ApproveApplication(
            application.RequestId,
            new OccupancyDecisionRequest { MoveInDate = "2026-04-01" });
        var sensitiveNote = fixture.Occupancy.MarkIdentityChecked(
            application.RequestId,
            new IdentityCheckRequest { Verified = true, Note = "Aadhaar 1234 5678 9012 checked." });
        var identityCheck = fixture.Occupancy.MarkIdentityChecked(
            application.RequestId,
            new IdentityCheckRequest { Verified = true, Note = "Checked the applicant's offline identity document in person." });
        var approved = fixture.Occupancy.ApproveApplication(
            application.RequestId,
            new OccupancyDecisionRequest { MoveInDate = "2026-04-01" });
        var ownerView = fixture.Occupancy.Get();

        Assert.AreEqual(ExitCode.Refused, unverifiedApproval.ExitCode);
        Assert.AreEqual(ExitCode.InvalidInput, sensitiveNote.ExitCode);
        Assert.AreEqual(ExitCode.Success, identityCheck.ExitCode);
        Assert.AreEqual(ExitCode.Success, approved.ExitCode);
        Assert.AreEqual("VERIFIED", ownerView.Applications.Single().IdentityStatus);
        Assert.AreEqual(1, ownerView.CurrentOccupancy.Count);
        Assert.AreEqual(0, ownerView.AvailableFlats.Count);

        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        var tenantView = fixture.Occupancy.Get();
        Assert.AreEqual(1, tenantView.CurrentOccupancy.Count);
        Assert.AreEqual("A-101", tenantView.CurrentOccupancy[0].FlatNumber);
    }

    [TestMethod]
    public void ManagerCanRequestForVerifiedTenantOnlyWhenAssigned()
    {
        using var fixture = CreateOwnerAndTenant();
        fixture.SignupAndVerify(new SignupRequest
        {
            FirstName = "Mina",
            LastName = "Patel",
            Email = "manager@example.com",
            Phone = "9987654321",
            Password = "Pass1!abcdef"
        });
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.Roles.ChangeRole("manager@example.com", RoleNames.Manager);
        CreateBuildingAndFlat(fixture);

        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        var unassigned = fixture.Occupancy.SubmitApplication(ApplicationRequest("asha@example.com"));
        Assert.AreEqual(ExitCode.Refused, unassigned.ExitCode);

        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.BuildingStaff.AssignStaff(new BuildingStaffRequest { Email = "manager@example.com" });
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        var submitted = fixture.Occupancy.SubmitApplication(ApplicationRequest("asha@example.com"));

        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        var application = fixture.Occupancy.Get().Applications.Single();
        Assert.AreEqual(ExitCode.Success, submitted.ExitCode);
        Assert.AreEqual("manager@example.com", application.RequestedByEmail);
        Assert.AreEqual("asha@example.com", application.TenantEmail);
    }

    [TestMethod]
    public void AssignedManager_SeesTenantSubmittedApplication()
    {
        using var fixture = CreateOwnerAndTenant();
        fixture.SignupAndVerify(new SignupRequest
        {
            FirstName = "Mina",
            LastName = "Patel",
            Email = "manager@example.com",
            Phone = "9987654321",
            Password = "Pass1!abcdef"
        });
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.Roles.ChangeRole("manager@example.com", RoleNames.Manager);
        CreateBuildingAndFlat(fixture);
        fixture.BuildingStaff.AssignStaff(new BuildingStaffRequest { Email = "manager@example.com" });

        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        var submitted = fixture.Occupancy.SubmitApplication(ApplicationRequest());
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        var managerView = fixture.Occupancy.Get();

        Assert.AreEqual(ExitCode.Success, submitted.ExitCode);
        Assert.AreEqual(1, managerView.Applications.Count);
        Assert.AreEqual("asha@example.com", managerView.Applications[0].TenantEmail);
        Assert.AreEqual("asha@example.com", managerView.Applications[0].RequestedByEmail);
    }

    [TestMethod]
    public void TenantApplication_StoresRequestedMoveInAndNeededUntil()
    {
        using var fixture = CreateOwnerAndTenant();
        CreateBuildingAndFlat(fixture);
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");

        var submitted = fixture.Occupancy.SubmitApplication(new OccupancyApplicationRequest
        {
            FlatId = 1,
            DateOfBirth = "1992-05-04",
            Address = "12 Lake Road, Pune",
            EmergencyContactName = "Ravi Menon",
            EmergencyContactPhone = "9123456789",
            Occupants = [new OtherOccupantRequest { Name = "Kiran Menon", Relationship = "Sibling", Age = 24 }],
            Occupation = "Designer",
            RequestedMoveIn = "2026-04-15",
            NeededUntil = "2026-10-15"
        });
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        var application = fixture.Occupancy.Get().Applications.Single();

        Assert.AreEqual(ExitCode.Success, submitted.ExitCode);
        Assert.AreEqual("2026-04-15", application.RequestedMoveIn);
        Assert.AreEqual("2026-10-15", application.NeededUntil);
    }

    [TestMethod]
    public void OwnerCanDirectAssignWithoutIdentityCheckOnlyWithAuditedReason()
    {
        using var fixture = CreateOwnerAndTenant();
        CreateBuildingAndFlat(fixture);
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        var tenantCannotAssign = fixture.Occupancy.DirectAssign(new DirectTenantAssignmentRequest
        {
            FlatId = 1,
            TenantEmail = "asha@example.com",
            MoveInDate = "2026-04-01",
            Reason = "Tenant cannot use owner override."
        });
        var application = fixture.Occupancy.SubmitApplication(ApplicationRequest());
        Assert.AreEqual(ExitCode.Success, application.ExitCode);
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");

        var missingReason = fixture.Occupancy.DirectAssign(new DirectTenantAssignmentRequest
        {
            FlatId = 1,
            TenantEmail = "asha@example.com",
            MoveInDate = "2026-04-01"
        });
        var assigned = fixture.Occupancy.DirectAssign(new DirectTenantAssignmentRequest
        {
            FlatId = 1,
            TenantEmail = "asha@example.com",
            MoveInDate = "2026-04-01",
            Reason = "Owner approved direct assignment after in-person document review."
        });
        var result = fixture.Occupancy.Get();
        var bypassRecord = result.Applications.Single(item => item.IdentityStatus == "BYPASSED");

        Assert.AreEqual(ExitCode.InvalidInput, missingReason.ExitCode);
        Assert.AreEqual(ExitCode.Refused, tenantCannotAssign.ExitCode);
        Assert.AreEqual(ExitCode.Success, assigned.ExitCode);
        Assert.AreEqual("Owner approved direct assignment after in-person document review.", bypassRecord.DecisionNote);
        Assert.AreEqual("DECLINED", result.Applications.Single(item => item.IdentityStatus == "PENDING").Status);
        Assert.AreEqual(1, result.CurrentOccupancy.Count);
    }

    [TestMethod]
    public void AssignedGuardCanSeeOnlyTheFlatAndTenantName()
    {
        using var fixture = CreateOwnerAndTenant();
        fixture.SignupAndVerify(new SignupRequest
        {
            FirstName = "Dev",
            LastName = "Rao",
            Email = "guard@example.com",
            Phone = "9987654321",
            Password = "Pass1!abcdef"
        });
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.Roles.ChangeRole("guard@example.com", RoleNames.Guard);
        CreateBuildingAndFlat(fixture);
        fixture.BuildingStaff.AssignStaff(new BuildingStaffRequest { Email = "guard@example.com" });
        fixture.Occupancy.DirectAssign(new DirectTenantAssignmentRequest
        {
            FlatId = 1,
            TenantEmail = "asha@example.com",
            MoveInDate = "2026-04-01",
            Reason = "Manual owner exception."
        });

        fixture.Auth.Login("guard@example.com", "Pass1!abcdef");
        var result = fixture.Occupancy.Get();
        var responseJson = JsonSerializer.Serialize(result);

        Assert.AreEqual(0, result.AvailableFlats.Count);
        Assert.AreEqual(0, result.Applications.Count);
        Assert.AreEqual(1, result.CurrentOccupancy.Count);
        Assert.AreEqual("A-101", result.CurrentOccupancy[0].FlatNumber);
        Assert.AreEqual("Asha Menon", result.CurrentOccupancy[0].TenantName);
        Assert.IsFalse(responseJson.Contains("TenantEmail", StringComparison.Ordinal));
        Assert.IsFalse(responseJson.Contains("MonthlyRent", StringComparison.Ordinal));
    }

    private static AuthFixture CreateOwnerAndTenant()
    {
        var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.SignupAndVerify(fixture.TenantSignup());
        return fixture;
    }

    private static void CreateBuildingAndFlat(AuthFixture fixture)
    {
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.Building.CreateBuilding(new BuildingRequest
        {
            Name = "Lakeview Residency",
            TimeZone = "Asia/Kolkata",
            DueDay = 5,
            GraceDays = 3,
            FeeType = "FIXED",
            FeeAmount = 500
        });
        fixture.Building.CreateFlat(new FlatRequest { Floor = "1", Number = "A-101", MonthlyRent = 18000 });
    }

    private static OccupancyApplicationRequest ApplicationRequest(string? tenantEmail = null) => new()
    {
        FlatId = 1,
        TenantEmail = tenantEmail,
        DateOfBirth = "1992-05-04",
        Address = "12 Lake Road, Pune",
        EmergencyContactName = "Ravi Menon",
        EmergencyContactPhone = "9123456789",
        Occupants = [new OtherOccupantRequest { Name = "Kiran Menon", Relationship = "Sibling", Age = 24 }],
        Occupation = "Designer"
    };
}
