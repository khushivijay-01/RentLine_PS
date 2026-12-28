using RentLine.Helpers;
using RentLine.Models;

namespace UnitTests;

[TestClass]
public sealed class ComplaintRepairTests
{
    [TestMethod]
    public void Complaint_Security_EmailsOwnerAndGuardWithoutAmount()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");

        var result = fixture.Complaints.Submit(new ComplaintRequest
        {
            Category = "SECURITY",
            Description = "Unknown person at the door of B-204 after 11 pm"
        });
        var ownerMail = fixture.Email.Sent.Last(mail => mail.RecipientEmail == "owner@example.com");
        var guardMail = fixture.Email.Sent.Last(mail => mail.RecipientEmail == "guard@example.com");

        Assert.AreEqual(ExitCode.Success, result.ExitCode);
        StringAssert.Contains(ownerMail.Body, "COMPLAINT-01");
        StringAssert.Contains(ownerMail.Body, "B-204");
        StringAssert.Contains(ownerMail.Body, "SECURITY");
        StringAssert.Contains(ownerMail.Body, "Unknown person");
        Assert.IsFalse(guardMail.Body.Contains("18000"));
        Assert.IsFalse(guardMail.Body.Contains("balance", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(fixture.Email.Sent.Any(mail => mail.RecipientEmail == "manager@example.com" && mail.Body.Contains("SECURITY")));
        Assert.IsTrue(fixture.Email.Sent.Any(mail => mail.RecipientEmail == "asha@example.com" && mail.Subject.Contains("complaint")));
    }

    [TestMethod]
    public void Complaint_Submit_AssignsUniqueComplaintNumber()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        fixture.Complaints.Submit(new ComplaintRequest { Category = "NOISE", Description = "Loud music" });
        fixture.Complaints.Submit(new ComplaintRequest { Category = "SECURITY", Description = "Unknown person" });

        var complaints = fixture.Complaints.Get().Complaints.OrderBy(item => item.Id).ToList();

        Assert.AreEqual("COMPLAINT-01", complaints[0].ComplaintNumber);
        Assert.AreEqual("COMPLAINT-02", complaints[1].ComplaintNumber);
        Assert.AreEqual(2, complaints.Select(item => item.ComplaintNumber).Distinct().Count());
    }

    [TestMethod]
    public void Complaint_DuplicateWithinSevenDays_LinksAndSendsNoSecondEmail()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        fixture.Complaints.Submit(new ComplaintRequest { Category = "NOISE", Description = "Loud music" });
        var mailCount = fixture.Email.Sent.Count;

        var linked = fixture.Complaints.Submit(new ComplaintRequest { Category = "NOISE", Description = "Loud music again" });
        var complaints = fixture.Complaints.Get().Complaints;

        Assert.AreEqual(ExitCode.Success, linked.ExitCode);
        Assert.AreEqual(mailCount, fixture.Email.Sent.Count);
        Assert.AreEqual(1, complaints.Count(item => item.Status == ComplaintCategories.Linked));
    }

    [TestMethod]
    public void Complaint_Maintenance_EmailsManagerAndOpensRepair()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");

        var result = fixture.Complaints.Submit(new ComplaintRequest { Category = "MAINTENANCE", Description = "Leaking tap" });
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        var repairs = fixture.Repairs.Get();

        Assert.AreEqual(ExitCode.Success, result.ExitCode);
        Assert.IsTrue(fixture.Email.Sent.Any(mail => mail.RecipientEmail == "manager@example.com" && mail.Body.Contains("MAINTENANCE")));
        Assert.AreEqual(1, repairs.Repairs.Count);
        Assert.AreEqual(RepairStatuses.Requested, repairs.Repairs[0].Status);
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        Assert.AreEqual(RepairStatuses.Requested, fixture.Complaints.Get().Complaints.Single().RepairStatus);
    }

    [TestMethod]
    public void Complaint_CloseBeforeTenantConfirm_IsRejected()
    {
        using var fixture = OpenRepair();
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        var complaintId = fixture.Complaints.Get().Complaints.Single().Id;

        var result = fixture.Complaints.ChangeStatus(complaintId, new ComplaintStatusRequest { Status = ComplaintCategories.Closed });

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
        Assert.AreEqual(ComplaintCategories.Open, fixture.Complaints.Get().Complaints.Single().Status);
    }

    [TestMethod]
    public void Complaint_CloseAfterTenantConfirm_Succeeds()
    {
        using var fixture = OpenRepair();
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        var repairId = fixture.Repairs.Get().Repairs[0].Id;
        fixture.Repairs.Assign(repairId, new RepairAssignRequest
        {
            WorkerName = "Ravi Worker",
            Phone = "9000000001",
            ScheduledAt = "2026-04-01T11:00:00"
        });
        fixture.Repairs.UpdateStatus(repairId, new RepairStatusRequest { Status = RepairStatuses.Scheduled });
        fixture.Repairs.UpdateStatus(repairId, new RepairStatusRequest { Status = RepairStatuses.InProgress });
        fixture.Repairs.UpdateStatus(repairId, new RepairStatusRequest { Status = RepairStatuses.Completed });
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        fixture.Repairs.Confirm(repairId);
        var complaintId = fixture.Complaints.Get().Complaints.Single().Id;
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");

        var result = fixture.Complaints.ChangeStatus(complaintId, new ComplaintStatusRequest { Status = ComplaintCategories.Closed });

        Assert.AreEqual(ExitCode.Success, result.ExitCode);
        Assert.AreEqual(ComplaintCategories.Closed, fixture.Complaints.Get().Complaints.Single().Status);
        Assert.AreEqual(RepairStatuses.Confirmed, fixture.Complaints.Get().Complaints.Single().RepairStatus);
    }

    [TestMethod]
    public void Owner_CannotEditComplaint()
    {
        using var fixture = OpenComplaint();
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        var complaintId = fixture.Complaints.Get().Complaints.Single().Id;

        var result = fixture.Complaints.Update(complaintId, new ComplaintRequest { Category = "OTHER", Description = "Changed" });

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
        Assert.AreEqual("SECURITY", fixture.Complaints.Get().Complaints.Single().Category);
    }

    [TestMethod]
    public void Owner_ClosesComplaint()
    {
        using var fixture = OpenComplaint();
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        var complaintId = fixture.Complaints.Get().Complaints.Single().Id;

        var result = fixture.Complaints.ChangeStatus(complaintId, new ComplaintStatusRequest { Status = ComplaintCategories.Closed });

        Assert.AreEqual(ExitCode.Success, result.ExitCode);
        Assert.AreEqual(ComplaintCategories.Closed, fixture.Complaints.Get().Complaints.Single().Status);
    }

    [TestMethod]
    public void Owner_CannotMarkComplaintInProgress()
    {
        using var fixture = OpenComplaint();
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        var complaintId = fixture.Complaints.Get().Complaints.Single().Id;

        var result = fixture.Complaints.ChangeStatus(complaintId, new ComplaintStatusRequest { Status = ComplaintCategories.InProgress });

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
        Assert.AreEqual(ComplaintCategories.Open, fixture.Complaints.Get().Complaints.Single().Status);
    }

    [TestMethod]
    public void Owner_CannotDeleteComplaint()
    {
        using var fixture = OpenComplaint();
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        var complaintId = fixture.Complaints.Get().Complaints.Single().Id;

        var result = fixture.Complaints.Delete(complaintId);

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
        Assert.AreEqual(1, fixture.Complaints.Get().Complaints.Count);
    }

    [TestMethod]
    public void Guard_ReadsComplaints()
    {
        using var fixture = OpenComplaint();
        fixture.Auth.Login("guard@example.com", "Pass1!abcdef");

        var result = fixture.Complaints.Get();

        Assert.AreEqual(ExitCode.Success, result.ExitCode);
        Assert.AreEqual(1, result.Complaints.Count);
        Assert.AreEqual("SECURITY", result.Complaints[0].Category);
        Assert.IsFalse(result.Complaints[0].Description.Contains("18000"));
    }

    [TestMethod]
    public void Guard_CannotSubmitComplaint()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("guard@example.com", "Pass1!abcdef");

        var result = fixture.Complaints.Submit(new ComplaintRequest { Category = "NOISE", Description = "Loud music" });

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
    }

    [TestMethod]
    public void Guard_CannotCloseComplaint()
    {
        using var fixture = OpenComplaint();
        fixture.Auth.Login("guard@example.com", "Pass1!abcdef");
        var complaintId = fixture.Complaints.Get().Complaints.Single().Id;

        var result = fixture.Complaints.ChangeStatus(complaintId, new ComplaintStatusRequest { Status = ComplaintCategories.Closed });

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        Assert.AreEqual(ComplaintCategories.Open, fixture.Complaints.Get().Complaints.Single().Status);
    }

    [TestMethod]
    public void Repair_AssignWithoutTenDigitPhone_IsInvalid()
    {
        using var fixture = OpenRepair();
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        var repairId = fixture.Repairs.Get().Repairs[0].Id;

        var result = fixture.Repairs.Assign(repairId, new RepairAssignRequest
        {
            WorkerName = "Ravi Worker",
            Phone = "12345",
            ScheduledAt = "2026-04-01T11:00:00"
        });

        Assert.AreEqual(ExitCode.InvalidInput, result.ExitCode);
        Assert.AreEqual("Phone number must be 10 digits.", result.Message);
        Assert.AreEqual(RepairStatuses.Requested, fixture.Repairs.Get().Repairs[0].Status);
    }

    [TestMethod]
    public void Repair_ConfirmFromRequested_IsRejected()
    {
        using var fixture = OpenRepair();
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        var repairId = fixture.Repairs.Get().Repairs[0].Id;

        var result = fixture.Repairs.Confirm(repairId);

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
    }

    [TestMethod]
    public void Repair_AssignThenTenantConfirm_FollowsStatusPath()
    {
        using var fixture = OpenRepair();
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        var repairId = fixture.Repairs.Get().Repairs[0].Id;
        var assigned = fixture.Repairs.Assign(repairId, new RepairAssignRequest
        {
            WorkerName = "Ravi Worker",
            Phone = "9000000001",
            ScheduledAt = "2026-04-01T11:00:00"
        });
        var assignedStatus = fixture.Repairs.Get().Repairs[0].Status;
        fixture.Repairs.UpdateStatus(repairId, new RepairStatusRequest { Status = RepairStatuses.Scheduled });
        fixture.Repairs.UpdateStatus(repairId, new RepairStatusRequest { Status = RepairStatuses.InProgress });
        fixture.Repairs.UpdateStatus(repairId, new RepairStatusRequest { Status = RepairStatuses.Completed });
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        var confirmed = fixture.Repairs.Confirm(repairId);

        Assert.AreEqual(ExitCode.Success, assigned.ExitCode);
        Assert.AreEqual(RepairStatuses.Assigned, assignedStatus);
        Assert.AreEqual(ExitCode.Success, confirmed.ExitCode);
        Assert.AreEqual(RepairStatuses.Confirmed, fixture.Repairs.Get().Repairs[0].Status);
        Assert.AreEqual("Ravi Worker", fixture.Repairs.Get().Repairs[0].WorkerName);
        Assert.AreEqual("COMPLAINT-01", fixture.Repairs.Get().Repairs[0].ComplaintNumber);
        Assert.AreEqual("2026-04-01T11:00:00", fixture.Repairs.Get().Repairs[0].ScheduledAt);
    }

    [TestMethod]
    public void Repair_Dispute_ReturnsToInProgress()
    {
        using var fixture = OpenRepair();
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        var repairId = fixture.Repairs.Get().Repairs[0].Id;
        fixture.Repairs.Assign(repairId, new RepairAssignRequest
        {
            WorkerName = "Ravi Worker",
            Phone = "9000000001",
            ScheduledAt = "2026-04-01T11:00:00"
        });
        fixture.Repairs.UpdateStatus(repairId, new RepairStatusRequest { Status = RepairStatuses.Scheduled });
        fixture.Repairs.UpdateStatus(repairId, new RepairStatusRequest { Status = RepairStatuses.InProgress });
        fixture.Repairs.UpdateStatus(repairId, new RepairStatusRequest { Status = RepairStatuses.Completed });
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");

        var disputed = fixture.Repairs.Dispute(repairId);

        Assert.AreEqual(ExitCode.Success, disputed.ExitCode);
        Assert.AreEqual(RepairStatuses.InProgress, fixture.Repairs.Get().Repairs[0].Status);
    }

    private static AuthFixture OpenRepair()
    {
        var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        fixture.Complaints.Submit(new ComplaintRequest { Category = "MAINTENANCE", Description = "Broken latch" });
        return fixture;
    }

    private static AuthFixture OpenComplaint()
    {
        var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        fixture.Complaints.Submit(new ComplaintRequest { Category = "SECURITY", Description = "Unknown person at the door" });
        return fixture;
    }
}
