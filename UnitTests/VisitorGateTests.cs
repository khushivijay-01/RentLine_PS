using RentLine.Helpers;
using RentLine.Models;

namespace UnitTests;

[TestClass]
public sealed class VisitorGateTests
{
    [TestMethod]
    public void Guard_SeesApprovedGuestAndAssignedWorker()
    {
        using var fixture = OccupiedWithApprovals();
        fixture.Auth.Login("guard@example.com", "Pass1!abcdef");

        var approved = fixture.Gate.GetApproved();

        Assert.AreEqual(ExitCode.Success, approved.ExitCode);
        Assert.IsTrue(approved.Visitors.Any(item => item.Kind == GateKinds.Guest && item.Name == "Neha Sharma" && item.Phone == "9811100011"));
        Assert.IsTrue(approved.Visitors.Any(item => item.Kind == GateKinds.Worker && item.Name == "Ravi Worker" && item.Phone == "9000000001"));
    }

    [TestMethod]
    public void Tenant_ApproveGuestWithoutPhone_IsInvalid()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");

        var approved = fixture.Gate.ApproveGuest(new GuestApprovalRequest { GuestName = "Neha Sharma", Date = "2026-04-01" });

        Assert.AreEqual(ExitCode.InvalidInput, approved.ExitCode);
        Assert.AreEqual("Phone number must be 10 digits.", approved.Message);
    }

    [TestMethod]
    public void Tenant_ApproveGuestForBuildingLocalToday_SucceedsAfterUtcDateChange()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Clock.UtcNow = new DateTime(2026, 4, 1, 20, 0, 0, DateTimeKind.Utc);
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");

        var approved = fixture.Gate.ApproveGuest(new GuestApprovalRequest
        {
            GuestName = "Neha Sharma",
            Phone = "9811100011",
            Date = "2026-04-02"
        });

        Assert.AreEqual(ExitCode.Success, approved.ExitCode);
    }

    [TestMethod]
    public void Tenant_ApproveGuestForPastDate_IsInvalid()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");

        var approved = fixture.Gate.ApproveGuest(new GuestApprovalRequest
        {
            GuestName = "Neha Sharma",
            Phone = "9811100011",
            Date = "2026-03-31"
        });

        Assert.AreEqual(ExitCode.InvalidInput, approved.ExitCode);
        Assert.AreEqual("Choose today or a later guest date.", approved.Message);
    }

    [TestMethod]
    public void Tenant_CannotSeeApprovedVisitors()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");

        var approved = fixture.Gate.GetApproved();

        Assert.AreEqual(ExitCode.Refused, approved.ExitCode);
    }

    [TestMethod]
    public void Guard_CanCheckOutApprovedGuest()
    {
        using var fixture = OccupiedWithApprovals();
        fixture.Auth.Login("guard@example.com", "Pass1!abcdef");
        fixture.Gate.CheckIn(new GateCheckInRequest { FlatId = 1, Name = "Neha Sharma", Kind = "GUEST", Direction = "IN" });

        var checkOut = fixture.Gate.CheckIn(new GateCheckInRequest { FlatId = 1, Name = "Neha Sharma", Kind = "GUEST", Direction = "OUT" });

        Assert.AreEqual(ExitCode.Success, checkOut.ExitCode);
        Assert.AreEqual("OUT", fixture.Gate.GetEntries().Entries[0].Direction);
        var visitor = fixture.Gate.GetApproved().Visitors.Single(item => item.Name == "Neha Sharma");
        Assert.IsFalse(visitor.Inside);
        Assert.AreEqual("Left", visitor.Status);
        Assert.IsFalse(visitor.CanCheckIn);
        Assert.IsFalse(visitor.CanCheckOut);
    }

    [TestMethod]
    public void Guard_SecondCheckIn_IsRefused()
    {
        using var fixture = OccupiedWithApprovals();
        fixture.Auth.Login("guard@example.com", "Pass1!abcdef");
        fixture.Gate.CheckIn(new GateCheckInRequest { FlatId = 1, Name = "Neha Sharma", Kind = "GUEST", Direction = "IN" });

        var second = fixture.Gate.CheckIn(new GateCheckInRequest { FlatId = 1, Name = "Neha Sharma", Kind = "GUEST", Direction = "IN" });

        Assert.AreEqual(ExitCode.Refused, second.ExitCode);
        Assert.AreEqual("This visitor has already checked in for this approval.", second.Message);
    }

    [TestMethod]
    public void Guard_CheckOutWithoutCheckIn_IsRefused()
    {
        using var fixture = OccupiedWithApprovals();
        fixture.Auth.Login("guard@example.com", "Pass1!abcdef");

        var checkOut = fixture.Gate.CheckIn(new GateCheckInRequest { FlatId = 1, Name = "Neha Sharma", Kind = "GUEST", Direction = "OUT" });

        Assert.AreEqual(ExitCode.Refused, checkOut.ExitCode);
        Assert.AreEqual("Check in this visitor before check-out.", checkOut.Message);
    }

    [TestMethod]
    public void Guard_SecondCheckOut_IsRefused()
    {
        using var fixture = OccupiedWithApprovals();
        fixture.Auth.Login("guard@example.com", "Pass1!abcdef");
        fixture.Gate.CheckIn(new GateCheckInRequest { FlatId = 1, Name = "Neha Sharma", Kind = "GUEST", Direction = "IN" });
        fixture.Gate.CheckIn(new GateCheckInRequest { FlatId = 1, Name = "Neha Sharma", Kind = "GUEST", Direction = "OUT" });

        var second = fixture.Gate.CheckIn(new GateCheckInRequest { FlatId = 1, Name = "Neha Sharma", Kind = "GUEST", Direction = "OUT" });

        Assert.AreEqual(ExitCode.Refused, second.ExitCode);
        Assert.AreEqual("This visitor is already checked out.", second.Message);
    }

    [TestMethod]
    public void Guard_OutdatedApproval_ShowsOutdatedAndRefusesGateAction()
    {
        using var fixture = OccupiedWithApprovals();
        fixture.Clock.UtcNow = new DateTime(2026, 4, 2, 10, 0, 0, DateTimeKind.Utc);
        fixture.Auth.Login("guard@example.com", "Pass1!abcdef");

        var visitor = fixture.Gate.GetApproved().Visitors.Single(item => item.Name == "Neha Sharma");
        var checkIn = fixture.Gate.CheckIn(new GateCheckInRequest { FlatId = 1, Name = "Neha Sharma", Kind = "GUEST", Direction = "IN" });
        var checkOut = fixture.Gate.CheckIn(new GateCheckInRequest { FlatId = 1, Name = "Neha Sharma", Kind = "GUEST", Direction = "OUT" });

        Assert.AreEqual("Outdated", visitor.Status);
        Assert.IsFalse(visitor.CanCheckIn);
        Assert.IsFalse(visitor.CanCheckOut);
        Assert.AreEqual(ExitCode.Refused, checkIn.ExitCode);
        Assert.AreEqual("This approval is outdated.", checkIn.Message);
        Assert.AreEqual(ExitCode.Refused, checkOut.ExitCode);
        Assert.AreEqual("This approval is outdated.", checkOut.Message);
    }

    [TestMethod]
    public void Guard_RecordsVisitorNamePhoneAndTimes()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("guard@example.com", "Pass1!abcdef");

        var saved = fixture.Visitors.Record(new VisitorLogRequest
        {
            PersonName = "Kiran Patel",
            Phone = "9811122233",
            CheckedInAt = "2026-04-01T10:00:00Z"
        });

        Assert.AreEqual(ExitCode.Success, saved.ExitCode);
        var log = fixture.Visitors.Get().Logs[0];
        Assert.AreEqual("Kiran Patel", log.PersonName);
        Assert.AreEqual("9811122233", log.Phone);
        Assert.AreEqual("", log.CheckedOutAt);
        Assert.IsTrue(fixture.Email.Sent.Any(mail => mail.RecipientEmail == "owner@example.com" && mail.Subject.Contains("visitor")));
        Assert.IsTrue(fixture.Email.Sent.Any(mail => mail.RecipientEmail == "guard@example.com" && mail.Subject.Contains("visitor")));
        Assert.IsFalse(fixture.Email.Sent.Any(mail => mail.RecipientEmail == "guard@example.com" && mail.Body.Contains("18000")));
    }

    [TestMethod]
    public void Guard_UpdatesVisitorCheckoutTime()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("guard@example.com", "Pass1!abcdef");
        fixture.Visitors.Record(new VisitorLogRequest
        {
            PersonName = "Kiran Patel",
            Phone = "9811122233",
            CheckedInAt = "2026-04-01T10:00:00Z"
        });
        var id = fixture.Visitors.Get().Logs[0].Id;

        var updated = fixture.Visitors.Update(id, new VisitorLogRequest
        {
            PersonName = "Kiran Patel",
            Phone = "9811122233",
            CheckedInAt = "2026-04-01T10:00:00Z",
            CheckedOutAt = "2026-04-01T11:30:00Z"
        });

        Assert.AreEqual(ExitCode.Success, updated.ExitCode);
        Assert.IsFalse(string.IsNullOrWhiteSpace(fixture.Visitors.Get().Logs[0].CheckedOutAt));
    }

    [TestMethod]
    public void Guard_VisitorWithoutPhone_IsInvalid()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("guard@example.com", "Pass1!abcdef");

        var saved = fixture.Visitors.Record(new VisitorLogRequest
        {
            PersonName = "Kiran Patel",
            Phone = "123",
            CheckedInAt = "2026-04-01T10:00:00Z"
        });

        Assert.AreEqual(ExitCode.InvalidInput, saved.ExitCode);
    }

    [TestMethod]
    public void VisitorRegister_DefaultsToTodayAndRejectsRangeOverTenDays()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("guard@example.com", "Pass1!abcdef");
        fixture.Visitors.Record(new VisitorLogRequest
        {
            PersonName = "Kiran Patel",
            Phone = "9811122233",
            CheckedInAt = "2026-04-01T10:00:00Z"
        });
        fixture.Clock.UtcNow = new DateTime(2026, 4, 3, 10, 0, 0, DateTimeKind.Utc);
        fixture.Visitors.Record(new VisitorLogRequest
        {
            PersonName = "Meera Shah",
            Phone = "9811122244",
            CheckedInAt = "2026-04-03T10:00:00Z"
        });

        var today = fixture.Visitors.Get();
        var older = fixture.Visitors.Get("2026-04-01", "2026-04-01");
        var tooWide = fixture.Visitors.Get("2026-03-20", "2026-04-03");

        Assert.AreEqual(ExitCode.Success, today.ExitCode);
        Assert.AreEqual(1, today.Logs.Count);
        Assert.AreEqual("Meera Shah", today.Logs[0].PersonName);
        Assert.AreEqual(1, older.Logs.Count);
        Assert.AreEqual("Kiran Patel", older.Logs[0].PersonName);
        Assert.AreEqual(ExitCode.InvalidInput, tooWide.ExitCode);
    }

    [TestMethod]
    public void Tenant_CannotRecordVisitor()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");

        var saved = fixture.Visitors.Record(new VisitorLogRequest
        {
            PersonName = "Kiran Patel",
            Phone = "9811122233",
            CheckedInAt = "2026-04-01T10:00:00Z"
        });

        Assert.AreEqual(ExitCode.Refused, saved.ExitCode);
    }

    [TestMethod]
    public void Guard_CanUpdateGateEntry()
    {
        using var fixture = OccupiedWithApprovals();
        fixture.Auth.Login("guard@example.com", "Pass1!abcdef");
        fixture.Gate.CheckIn(new GateCheckInRequest { FlatId = 1, Name = "Neha Sharma", Kind = "GUEST" });
        var id = fixture.Gate.GetEntries().Entries[0].Id;

        var updated = fixture.Gate.UpdateEntry(id, new GateCheckInRequest
        {
            Name = "Neha Sharma",
            Kind = "GUEST",
            Direction = "OUT"
        });

        Assert.AreEqual(ExitCode.Success, updated.ExitCode);
        Assert.AreEqual("OUT", fixture.Gate.GetEntries().Entries[0].Direction);
    }

    private static AuthFixture OccupiedWithApprovals()
    {
        var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        fixture.Gate.ApproveGuest(new GuestApprovalRequest { GuestName = "Neha Sharma", Phone = "9811100011", Date = "2026-04-01" });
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
        return fixture;
    }
}
