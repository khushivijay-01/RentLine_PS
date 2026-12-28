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
        Assert.AreEqual("2026-12-31", application.NeededUntil);
        Assert.AreEqual("2026-04-01", application.RequestedMoveIn);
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
    public void TenantApplication_SecondPendingApplication_IsRejected()
    {
        using var fixture = CreateOwnerAndTenant();
        CreateBuildingAndFlat(fixture);
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.Building.CreateFlat(new FlatRequest { Floor = "2", Number = "B-204", MonthlyRent = 18000 });
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        var first = fixture.Occupancy.SubmitApplication(ApplicationRequest());
        var secondRequest = ApplicationRequest();
        var second = fixture.Occupancy.SubmitApplication(new OccupancyApplicationRequest
        {
            FlatId = 2,
            DateOfBirth = secondRequest.DateOfBirth,
            Address = secondRequest.Address,
            EmergencyContactName = secondRequest.EmergencyContactName,
            EmergencyContactPhone = secondRequest.EmergencyContactPhone,
            Occupants = secondRequest.Occupants,
            Occupation = secondRequest.Occupation,
            NeededUntil = secondRequest.NeededUntil,
            RequestedMoveIn = secondRequest.RequestedMoveIn
        });

        Assert.AreEqual(ExitCode.Success, first.ExitCode);
        Assert.AreEqual(ExitCode.Refused, second.ExitCode);
        Assert.AreEqual(1, fixture.Occupancy.Get().Applications.Count);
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
    public void CompetingApplications_AssigningOneClosesOtherAndOccupiedFlatCannotBeDeleted()
    {
        using var fixture = CreateOwnerAndTenant();
        fixture.SignupAndVerify(new SignupRequest
        {
            FirstName = "Mina",
            LastName = "Patel",
            Email = "mina@example.com",
            Phone = "9987654321",
            Password = "Pass1!abcdef"
        });
        CreateBuildingAndFlat(fixture);

        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        var availableFlat = fixture.Occupancy.Get().AvailableFlats.Single();
        var firstSubmission = fixture.Occupancy.SubmitApplication(ApplicationRequest());
        fixture.Auth.Login("mina@example.com", "Pass1!abcdef");
        var secondSubmission = fixture.Occupancy.SubmitApplication(ApplicationRequest());

        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        var applications = fixture.Occupancy.Get().Applications;
        var first = applications.Single(item => item.TenantEmail == "asha@example.com");
        var second = applications.Single(item => item.TenantEmail == "mina@example.com");
        fixture.Occupancy.MarkIdentityChecked(first.RequestId, new IdentityCheckRequest
        {
            Verified = true,
            Note = "Checked in person."
        });
        fixture.Occupancy.MarkIdentityChecked(second.RequestId, new IdentityCheckRequest
        {
            Verified = true,
            Note = "Checked in person."
        });
        var approval = fixture.Occupancy.ApproveApplication(
            first.RequestId,
            new OccupancyDecisionRequest { MoveInDate = "2026-04-01" });
        var finalApplications = fixture.Occupancy.Get().Applications;
        var deleteOccupiedFlat = fixture.Building.DeleteFlat(1);

        Assert.AreEqual(ExitCode.Success, firstSubmission.ExitCode);
        Assert.AreEqual(ExitCode.Success, secondSubmission.ExitCode);
        Assert.AreEqual("SEMI_FURNISHED", availableFlat.Furnishing);
        Assert.AreEqual("Balcony and wardrobes included.", availableFlat.Description);
        Assert.AreEqual(ExitCode.Success, approval.ExitCode);
        Assert.AreEqual(1, fixture.Occupancy.Get().CurrentOccupancy.Count);
        Assert.AreEqual("APPROVED", finalApplications.Single(item => item.RequestId == first.RequestId).Status);
        Assert.AreEqual("DECLINED", finalApplications.Single(item => item.RequestId == second.RequestId).Status);
        Assert.AreEqual("Flat was assigned to another tenant.", finalApplications.Single(item => item.RequestId == second.RequestId).DecisionNote);
        Assert.AreEqual(ExitCode.Refused, deleteOccupiedFlat.ExitCode);
        Assert.AreEqual("A flat with occupancy or activity history cannot be deleted.", deleteOccupiedFlat.Message);
    }

    [TestMethod]
    public void AssignedGuardCanSeeFlatTenantNameAndPhone()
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
        fixture.Building.CreateFlat(new FlatRequest
        {
            Floor = "1",
            Number = "A-102",
            MonthlyRent = 19000,
            Furnishing = "UNFURNISHED",
            Description = "Corner flat."
        });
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
        Assert.AreEqual("9123456780", result.CurrentOccupancy[0].TenantPhone);
        Assert.IsNull(result.CurrentOccupancy[0].TenantEmail);
        Assert.IsNull(result.CurrentOccupancy[0].LastPaymentDate);
        Assert.AreEqual(1, result.VacantFlats.Count);
        Assert.AreEqual("A-102", result.VacantFlats[0].Number);
        Assert.AreEqual("1", result.VacantFlats[0].Floor);
        Assert.IsTrue(responseJson.Contains("TenantPhone", StringComparison.Ordinal));
        Assert.IsFalse(responseJson.Contains("TenantEmail", StringComparison.Ordinal));
        Assert.IsFalse(responseJson.Contains("LastPaymentDate", StringComparison.Ordinal));
        Assert.IsFalse(responseJson.Contains("MonthlyRent", StringComparison.Ordinal));
        Assert.IsFalse(responseJson.Contains("19000", StringComparison.Ordinal));
    }

    [TestMethod]
    public void UnassignedGuardCannotSeeVacantFlats()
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

        fixture.Auth.Login("guard@example.com", "Pass1!abcdef");
        var result = fixture.Occupancy.Get();

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
        Assert.AreEqual(0, result.VacantFlats.Count);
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
        fixture.Building.CreateFlat(new FlatRequest
        {
            Floor = "1",
            Number = "A-101",
            MonthlyRent = 18000,
            Furnishing = "SEMI_FURNISHED",
            Description = "Balcony and wardrobes included."
        });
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
        Occupation = "Designer",
        NeededUntil = "2026-12-31",
        RequestedMoveIn = "2026-04-01"
    };
}
