using RentLine.Helpers;
using RentLine.Models;

namespace UnitTests;

[TestClass]
public sealed class GapFillTests
{
    [TestMethod]
    public void Repair_Assign_StaysAssignedUntilScheduled()
    {
        using var fixture = OpenRepair();
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        var repairId = fixture.Repairs.Get().Repairs[0].Id;

        var assigned = fixture.Repairs.Assign(repairId, Worker());
        var status = fixture.Repairs.Get().Repairs[0].Status;
        var jumped = fixture.Repairs.UpdateStatus(repairId, new RepairStatusRequest { Status = RepairStatuses.InProgress });

        Assert.AreEqual(ExitCode.Success, assigned.ExitCode);
        Assert.AreEqual(RepairStatuses.Assigned, status);
        Assert.AreEqual(ExitCode.Refused, jumped.ExitCode);
    }

    [TestMethod]
    public void Repair_ConfirmFromRequested_IsRejected()
    {
        using var fixture = OpenRepair();
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");

        var result = fixture.Repairs.Confirm(fixture.Repairs.Get().Repairs[0].Id);

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
    }

    [TestMethod]
    public void Building_ManagerCannotChangeLateFeeRule()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");

        var result = fixture.Building.UpdateBuilding(1, new BuildingRequest
        {
            Name = "Lakeview Residency",
            TimeZone = "Asia/Kolkata",
            DueDay = 5,
            GraceDays = 3,
            FeeType = "PERCENT",
            FeeAmount = 10
        });

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
    }

    [TestMethod]
    public void Fees_Percent_PostsPercentOfOpenBalance()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.Building.UpdateBuilding(1, new BuildingRequest
        {
            Name = "Lakeview Residency",
            TimeZone = "Asia/Kolkata",
            DueDay = 5,
            GraceDays = 3,
            FeeType = "PERCENT",
            FeeAmount = 10
        });
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        fixture.Ledger.RunRent(new RentRunRequest { Period = "2026-04" });
        fixture.Clock.UtcNow = new DateTime(2026, 5, 5, 10, 0, 0, DateTimeKind.Utc);

        var result = fixture.Ledger.RunFees(new FeeRunRequest());
        var statement = fixture.Ledger.GetStatement(null, 1, null);

        Assert.AreEqual(ExitCode.Success, result.ExitCode);
        Assert.AreEqual(1800, statement.Stay!.Lines.Single(line => line.Type == LedgerTypes.LateFee).Amount);
    }

    [TestMethod]
    public void Gate_UnassignedGuard_CannotCheckIn()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.SignupAndVerify(new SignupRequest
        {
            FirstName = "Hari",
            LastName = "Nair",
            Email = "hari@example.com",
            Phone = "9000000099",
            Password = "Pass1!abcdef"
        });
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.Roles.ChangeRole("hari@example.com", RoleNames.Guard);
        fixture.Auth.Login("hari@example.com", "Pass1!abcdef");

        var result = fixture.Gate.CheckIn(new GateCheckInRequest { FlatId = 1, Name = "Neha Sharma", Kind = "GUEST" });
        var guests = fixture.Gate.GetGuests();

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
        Assert.AreEqual(ExitCode.Refused, guests.ExitCode);
    }

    [TestMethod]
    public void Gate_UnassignedManager_CannotReadGuests()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.SignupAndVerify(new SignupRequest
        {
            FirstName = "Hari",
            LastName = "Nair",
            Email = "hari.manager@example.com",
            Phone = "9000000088",
            Password = "Pass1!abcdef"
        });
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.Roles.ChangeRole("hari.manager@example.com", RoleNames.Manager);
        fixture.Auth.Login("hari.manager@example.com", "Pass1!abcdef");

        var guests = fixture.Gate.GetGuests();

        Assert.AreEqual(ExitCode.Refused, guests.ExitCode);
    }

    [TestMethod]
    public void Receipts_Get_ReturnsSavedPayment()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Clock.UtcNow = new DateTime(2026, 4, 4, 10, 0, 0, DateTimeKind.Utc);
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        fixture.Ledger.RunRent(new RentRunRequest { Period = "2026-04" });
        fixture.Ledger.RecordPayment(new PaymentRequest
        {
            FlatId = 1,
            Amount = 1000,
            Date = "2026-04-04",
            Method = "UPI",
            Reference = "UPI-1",
            Key = "receipt-get"
        });

        var receipts = fixture.Ledger.GetReceipts();
        fixture.Auth.Login("guard@example.com", "Pass1!abcdef");
        var refused = fixture.Ledger.GetReceipts();

        Assert.AreEqual(ExitCode.Success, receipts.ExitCode);
        Assert.AreEqual(1, receipts.Receipts.Count);
        Assert.AreEqual("UPI-1", receipts.Receipts[0].Reference);
        Assert.AreEqual(17000, receipts.Receipts[0].RemainingBalance);
        Assert.AreEqual(ExitCode.Refused, refused.ExitCode);
    }

    [TestMethod]
    public void EmailLog_Owner_CanRead_TenantIsRefused()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        var ownerView = fixture.EmailLog.Get();
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        var tenantView = fixture.EmailLog.Get();

        Assert.AreEqual(ExitCode.Success, ownerView.ExitCode);
        Assert.IsTrue(ownerView.Notices.Count > 0);
        Assert.AreEqual(ExitCode.Refused, tenantView.ExitCode);
    }

    [TestMethod]
    public void Occupancy_DirectAssign_EmailsTenantWithoutGuardAmount()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();

        Assert.IsTrue(fixture.Email.Sent.Any(mail => mail.RecipientEmail == "asha@example.com" && mail.Subject.Contains("move-in")));
        Assert.IsFalse(fixture.Email.Sent.Any(mail => mail.RecipientEmail == "guard@example.com" && mail.Body.Contains("18000")));
    }

    [TestMethod]
    public void Deposit_EmailsTenantOwnerAndManager_NotGuard()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");

        var result = fixture.Ledger.RecordDeposit(new DepositRequest { FlatId = 1, Amount = 36000, Date = "2026-04-01" });

        Assert.AreEqual(ExitCode.Success, result.ExitCode);
        Assert.IsTrue(fixture.Email.Sent.Any(mail => mail.RecipientEmail == "asha@example.com" && mail.Subject.Contains("deposit")));
        Assert.IsTrue(fixture.Email.Sent.Any(mail => mail.RecipientEmail == "owner@example.com" && mail.Subject.Contains("deposit")));
        Assert.IsTrue(fixture.Email.Sent.Any(mail => mail.RecipientEmail == "manager@example.com" && mail.Subject.Contains("deposit")));
        Assert.IsFalse(fixture.Email.Sent.Any(mail => mail.RecipientEmail == "guard@example.com" && mail.Subject.Contains("deposit")));
    }

    [TestMethod]
    public void Occupancy_WithdrawPendingApplication_Succeeds()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.SignupAndVerify(fixture.TenantSignup());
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
        fixture.Building.CreateFlat(new FlatRequest { Floor = "1", Number = "A-101", MonthlyRent = 15000 });
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        fixture.Occupancy.SubmitApplication(new OccupancyApplicationRequest
        {
            FlatId = 1,
            DateOfBirth = "1998-04-12",
            Address = "12 Lake Road",
            EmergencyContactName = "Ravi Menon",
            EmergencyContactPhone = "9123456781",
            Occupants = [],
            Occupation = "Engineer",
            NeededUntil = "2026-12-31",
            RequestedMoveIn = "2026-04-01"
        });
        var requestId = fixture.Occupancy.Get().Applications.Single().RequestId;

        var withdrawn = fixture.Occupancy.WithdrawApplication(requestId);

        Assert.AreEqual(ExitCode.Success, withdrawn.ExitCode);
        Assert.AreEqual(OccupancyStatuses.Withdrawn, fixture.Occupancy.Get().Applications.Single().Status);
    }

    private static AuthFixture OpenRepair()
    {
        var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        fixture.Complaints.Submit(new ComplaintRequest { Category = "MAINTENANCE", Description = "Broken latch" });
        return fixture;
    }

    private static RepairAssignRequest Worker() => new()
    {
        WorkerName = "Ravi Worker",
        Phone = "9000000001",
        ScheduledAt = "2026-04-01T11:00:00"
    };
}
