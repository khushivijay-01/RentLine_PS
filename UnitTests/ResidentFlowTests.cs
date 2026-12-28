using System.Text.Json;
using RentLine.Helpers;
using RentLine.Models;

namespace UnitTests;

[TestClass]
public sealed class ResidentFlowTests
{
    [TestMethod]
    public void TenantOverview_ShowsDueDayGraceAndOfficeContacts()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");

        var overview = fixture.BuildingOverview.Get().Overview!;

        Assert.AreEqual(5, overview.DueDay);
        Assert.AreEqual(3, overview.GraceDays);
        Assert.AreEqual("FIXED", overview.FeeType);
        Assert.AreEqual(500, overview.FeeAmount);
        Assert.IsTrue(overview.Contacts.Any(contact => contact.RoleName == RoleNames.Owner && contact.Phone == "9876543210"));
        Assert.IsTrue(overview.Contacts.Any(contact => contact.RoleName == RoleNames.Manager && contact.Email == "manager@example.com"));
        Assert.IsTrue(overview.Contacts.Any(contact => contact.RoleName == RoleNames.Guard && contact.Phone == "9876501234"));
    }

    [TestMethod]
    public void GuardOverview_HidesLateFeeAmount()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("guard@example.com", "Pass1!abcdef");

        var overview = fixture.BuildingOverview.Get().Overview!;
        var json = JsonSerializer.Serialize(overview);

        Assert.AreEqual(5, overview.DueDay);
        Assert.IsNull(overview.FeeAmount);
        Assert.IsFalse(json.Contains("FeeAmount", StringComparison.Ordinal));
        Assert.IsFalse(json.Contains("500", StringComparison.Ordinal));
    }

    [TestMethod]
    public void TenantStatement_ShowsDueDayGraceAndRentChargeStatus()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Clock.UtcNow = new DateTime(2026, 4, 6, 10, 0, 0, DateTimeKind.Utc);
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        fixture.Ledger.RunRent(new RentRunRequest { Period = "2026-04" });

        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        var statement = fixture.Ledger.GetStatement(null, 1, null).Stay!;
        var charge = statement.RentCharges.Single();

        Assert.AreEqual(1, statement.DueDay);
        Assert.AreEqual(3, statement.GraceDays);
        Assert.AreEqual("2026-05-01", charge.DueDate);
        Assert.AreEqual("2026-05-04", charge.GraceEndsOn);
        Assert.AreEqual(RentChargeStatuses.Upcoming, charge.Status);
        Assert.AreEqual(18000, charge.AmountRemaining);
    }

    [TestMethod]
    public void OwnerOccupancy_ShowsTenantContactMoveInPaymentAndComplaint()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Clock.UtcNow = new DateTime(2026, 4, 6, 10, 0, 0, DateTimeKind.Utc);
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        fixture.Ledger.RecordPayment(new PaymentRequest
        {
            FlatId = 1,
            Amount = 1000,
            Date = "2026-04-06",
            Method = "UPI",
            Reference = "UPI-1000",
            Key = "resident-pay"
        });
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        fixture.Complaints.Submit(new ComplaintRequest { Category = "NOISE", Description = "Loud music after 11 pm" });

        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        var resident = fixture.Occupancy.Get().CurrentOccupancy.Single();

        Assert.AreEqual("asha@example.com", resident.TenantEmail);
        Assert.AreEqual("9123456780", resident.TenantPhone);
        Assert.AreEqual("2026-04-01", resident.MoveIn);
        Assert.IsFalse(string.IsNullOrWhiteSpace(resident.LastPaymentDate));
        Assert.AreEqual("NOISE", resident.LastComplaintCategory);
        Assert.AreEqual(ComplaintCategories.Open, resident.LastComplaintStatus);
    }

    [TestMethod]
    public void Manager_ClosesComplaint_AndTenantSeesClosedStatus()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        fixture.Complaints.Submit(new ComplaintRequest { Category = "CLEANLINESS", Description = "Stairwell was not swept" });
        var complaintId = fixture.Complaints.Get().Complaints.Single().Id;

        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        var started = fixture.Complaints.ChangeStatus(complaintId, new ComplaintStatusRequest { Status = ComplaintCategories.InProgress });
        var closed = fixture.Complaints.ChangeStatus(complaintId, new ComplaintStatusRequest { Status = ComplaintCategories.Closed });

        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        var tenantComplaint = fixture.Complaints.Get().Complaints.Single();

        Assert.AreEqual(ExitCode.Success, started.ExitCode);
        Assert.AreEqual(ExitCode.Success, closed.ExitCode);
        Assert.AreEqual(ComplaintCategories.Closed, tenantComplaint.Status);
        Assert.IsFalse(string.IsNullOrWhiteSpace(tenantComplaint.SubmittedAt));
        Assert.IsFalse(string.IsNullOrWhiteSpace(tenantComplaint.ModifiedAt));
    }

    [TestMethod]
    public void Tenant_CannotCloseComplaint()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");
        fixture.Complaints.Submit(new ComplaintRequest { Category = "OTHER", Description = "Lift is noisy" });
        var complaintId = fixture.Complaints.Get().Complaints.Single().Id;

        var refused = fixture.Complaints.ChangeStatus(complaintId, new ComplaintStatusRequest { Status = ComplaintCategories.Closed });

        Assert.AreEqual(ExitCode.Refused, refused.ExitCode);
        Assert.AreEqual(ComplaintCategories.Open, fixture.Complaints.Get().Complaints.Single().Status);
    }
}
