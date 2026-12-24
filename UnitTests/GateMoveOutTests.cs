using RentLine.Helpers;
using RentLine.Models;

namespace UnitTests;

[TestClass]
public sealed class GateMoveOutTests
{
    [TestMethod]
    public void Gate_ApprovedGuest_CanCheckIn()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        var approved = fixture.Gate.ApproveGuest(new GuestApprovalRequest { GuestName = "Neha Sharma", Phone = "9811100011", Date = "2026-04-01" });
        fixture.Auth.Login("guard@example.com", "Pass1!abcdef");

        var checkIn = fixture.Gate.CheckIn(new GateCheckInRequest
        {
            FlatId = 1,
            Name = "Neha Sharma",
            Kind = "GUEST"
        });

        Assert.AreEqual(ExitCode.Success, approved.ExitCode);
        Assert.AreEqual(ExitCode.Success, checkIn.ExitCode);
        Assert.AreEqual("Neha Sharma", fixture.Gate.GetEntries().Entries[0].PersonName);
    }

    [TestMethod]
    public void Gate_GuestWithoutApproval_IsRefused()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("guard@example.com", "Pass1!abcdef");

        var checkIn = fixture.Gate.CheckIn(new GateCheckInRequest
        {
            FlatId = 1,
            Name = "Neha Sharma",
            Kind = "GUEST"
        });

        Assert.AreEqual(ExitCode.Refused, checkIn.ExitCode);
    }

    [TestMethod]
    public void Gate_Worker_RequiresRepairAssignedThatDay()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("guard@example.com", "Pass1!abcdef");
        var refused = fixture.Gate.CheckIn(new GateCheckInRequest { FlatId = 1, Name = "Ravi Worker", Kind = "WORKER" });

        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        fixture.Complaints.Submit(new ComplaintRequest { Category = "MAINTENANCE", Description = "Tap leak" });
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        var repairId = fixture.Repairs.Get().Repairs[0].Id;
        fixture.Repairs.Assign(repairId, new RepairAssignRequest
        {
            WorkerName = "Ravi Worker",
            Phone = "9000000001",
            ScheduledAt = "2026-04-01T11:00:00"
        });
        fixture.Auth.Login("guard@example.com", "Pass1!abcdef");
        var allowed = fixture.Gate.CheckIn(new GateCheckInRequest { FlatId = 1, Name = "Ravi Worker", Kind = "WORKER" });

        Assert.AreEqual(ExitCode.Refused, refused.ExitCode);
        Assert.AreEqual(ExitCode.Success, allowed.ExitCode);
    }

    [TestMethod]
    public void Guard_CannotRecordPayment()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("guard@example.com", "Pass1!abcdef");

        var result = fixture.Ledger.RecordPayment(new PaymentRequest
        {
            FlatId = 1,
            Amount = 1000,
            Date = "2026-04-04",
            Method = "UPI",
            Reference = "NOPE",
            Key = "guard-pay"
        });

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
    }

    [TestMethod]
    public void MoveOut_OwnerApproval_ClosesStayAndKeepsPreviousStatement()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        fixture.Ledger.RecordDeposit(new DepositRequest { FlatId = 1, Amount = 36000, Date = "2026-04-01" });
        fixture.Ledger.RunRent(new RentRunRequest { Period = "2026-04" });
        var requested = fixture.Occupancy.RequestMoveOut(new MoveOutRequestDto { FlatId = 1, MoveOutDate = "2026-04-01" });
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        var requestId = fixture.Occupancy.Get().MoveOutRequests.Single().RequestId;
        var approved = fixture.Occupancy.ApproveMoveOut(requestId, new MoveOutDecisionRequest
        {
            MoveOutDate = "2026-04-01",
            DamageAmount = 1500,
            Note = "Broken bedroom latch"
        });
        var stayId = fixture.Ledger.Get().Stays.Single(stay => stay.FlatNumber == "B-204").StayId;
        var applied = fixture.Ledger.ApplyDeposit(stayId);
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        var previous = fixture.Ledger.GetStatement(stayId, null, null);

        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.SignupAndVerify(new SignupRequest
        {
            FirstName = "Kiran",
            LastName = "Shah",
            Email = "kiran@example.com",
            Phone = "9111111111",
            Password = "Pass1!abcdef"
        });
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.Occupancy.DirectAssign(new DirectTenantAssignmentRequest
        {
            FlatId = 1,
            TenantEmail = "kiran@example.com",
            MoveInDate = "2026-04-01",
            Reason = "Next tenant after move-out."
        });
        fixture.Auth.Login("kiran@example.com", "Pass1!abcdef");
        var nextStay = fixture.Ledger.GetStatement(null, 1, null);
        var previousAgain = fixture.Ledger.GetStatement(stayId, null, null);

        Assert.AreEqual(ExitCode.Success, requested.ExitCode);
        Assert.AreEqual(ExitCode.Success, approved.ExitCode);
        Assert.AreEqual(ExitCode.Success, applied.ExitCode);
        Assert.IsTrue(previous.Stay!.Lines.Any(line => line.Type == LedgerTypes.DepositCollected));
        Assert.IsTrue(previous.Stay.Lines.Any(line => line.Type == LedgerTypes.Damage && line.Amount == 1500));
        Assert.AreEqual(0, nextStay.Stay!.Balance);
        Assert.AreEqual(ExitCode.Refused, previousAgain.ExitCode);
    }

    [TestMethod]
    public void MoveOut_FutureDate_IsAcceptedForOwnerApprovalLater()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");

        var requested = fixture.Occupancy.RequestMoveOut(new MoveOutRequestDto { FlatId = 1, MoveOutDate = "2026-04-15" });
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        var requestId = fixture.Occupancy.Get().MoveOutRequests.Single().RequestId;
        var earlyApproval = fixture.Occupancy.ApproveMoveOut(requestId, new MoveOutDecisionRequest { MoveOutDate = "2026-04-15" });
        fixture.Clock.UtcNow = new DateTime(2026, 4, 15, 10, 0, 0, DateTimeKind.Utc);
        var approved = fixture.Occupancy.ApproveMoveOut(requestId, new MoveOutDecisionRequest { MoveOutDate = "2026-04-15" });

        Assert.AreEqual(ExitCode.Success, requested.ExitCode);
        Assert.AreEqual(ExitCode.Refused, earlyApproval.ExitCode);
        Assert.AreEqual(ExitCode.Success, approved.ExitCode);
    }

    [TestMethod]
    public void MoveOut_DateBeforeMoveIn_IsRejected()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");

        var result = fixture.Occupancy.RequestMoveOut(new MoveOutRequestDto { FlatId = 1, MoveOutDate = "2026-03-31" });

        Assert.AreEqual(ExitCode.InvalidInput, result.ExitCode);
    }

    [TestMethod]
    public void Tenant_CannotMoveSelfOut()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");

        var result = fixture.Occupancy.RequestMoveOut(new MoveOutRequestDto { FlatId = 1, MoveOutDate = "2026-04-01" });

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
    }
}
