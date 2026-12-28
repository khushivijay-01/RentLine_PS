using RentLine.Helpers;
using RentLine.Models;

namespace UnitTests;

[TestClass]
public sealed class DueReminderTests
{
    [TestMethod]
    public void SendDueReminders_OnDueDay_UnpaidCharge_EmailsTenantOwnerAndManager()
    {
        using var fixture = OccupiedWithAprilRent();
        fixture.Clock.UtcNow = new DateTime(2026, 5, 1, 10, 0, 0, DateTimeKind.Utc);

        fixture.DueReminders.SendDueReminders();

        Assert.IsTrue(fixture.Email.Sent.Any(mail => mail.RecipientEmail == "asha@example.com" && mail.Subject.Contains("rent due") && mail.Body.Contains("18000")));
        Assert.IsTrue(fixture.Email.Sent.Any(mail => mail.RecipientEmail == "owner@example.com" && mail.Subject.Contains("rent due")));
        Assert.IsTrue(fixture.Email.Sent.Any(mail => mail.RecipientEmail == "manager@example.com" && mail.Subject.Contains("rent due")));
        Assert.IsFalse(fixture.Email.Sent.Any(mail => mail.RecipientEmail == "guard@example.com" && mail.Subject.Contains("rent due")));
    }

    [TestMethod]
    public void SendDueReminders_DayBeforeDue_SendsNothing()
    {
        using var fixture = OccupiedWithAprilRent();
        fixture.Clock.UtcNow = new DateTime(2026, 4, 30, 10, 0, 0, DateTimeKind.Utc);
        var before = fixture.Email.Sent.Count(mail => mail.Subject.Contains("rent due"));

        fixture.DueReminders.SendDueReminders();

        Assert.AreEqual(before, fixture.Email.Sent.Count(mail => mail.Subject.Contains("rent due")));
    }

    [TestMethod]
    public void SendDueReminders_PaidCharge_SendsNothing()
    {
        using var fixture = OccupiedWithAprilRent();
        fixture.Clock.UtcNow = new DateTime(2026, 4, 20, 10, 0, 0, DateTimeKind.Utc);
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        fixture.Ledger.RecordPayment(new PaymentRequest
        {
            FlatId = 1,
            Amount = 18000,
            Date = "2026-04-20",
            Method = "UPI",
            Reference = "UPI-PAID",
            Key = "paid-april"
        });
        fixture.Clock.UtcNow = new DateTime(2026, 5, 1, 10, 0, 0, DateTimeKind.Utc);

        fixture.DueReminders.SendDueReminders();

        Assert.IsFalse(fixture.Email.Sent.Any(mail => mail.Subject.Contains("rent due")));
    }

    [TestMethod]
    public void SendDueReminders_SecondRunSameDay_SendsNoSecondEmail()
    {
        using var fixture = OccupiedWithAprilRent();
        fixture.Clock.UtcNow = new DateTime(2026, 5, 1, 10, 0, 0, DateTimeKind.Utc);
        fixture.DueReminders.SendDueReminders();
        var firstCount = fixture.Email.Sent.Count(mail => mail.Subject.Contains("rent due"));

        fixture.DueReminders.SendDueReminders();

        Assert.AreEqual(firstCount, fixture.Email.Sent.Count(mail => mail.Subject.Contains("rent due")));
        Assert.IsTrue(firstCount > 0);
    }

    private static AuthFixture OccupiedWithAprilRent()
    {
        var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        fixture.Ledger.RunRent(new RentRunRequest { Period = "2026-04" });
        return fixture;
    }
}
