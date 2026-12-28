using RentLine.Helpers;
using RentLine.Models;

namespace UnitTests;

[TestClass]
public sealed class LateFeeTests
{
    [TestMethod]
    public void Fees_InsideGrace_PostsNothing()
    {
        using var fixture = ChargedStay();
        fixture.Clock.UtcNow = new DateTime(2026, 5, 4, 10, 0, 0, DateTimeKind.Utc);
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");

        var result = fixture.Ledger.RunFees(new FeeRunRequest());
        var statement = fixture.Ledger.GetStatement(null, 1, null);

        Assert.AreEqual(ExitCode.Success, result.ExitCode);
        Assert.AreEqual(0, statement.Stay!.Lines.Count(line => line.Type == LedgerTypes.LateFee));
    }

    [TestMethod]
    public void Fees_PaymentOnLastGraceDay_PostsNothing()
    {
        using var fixture = ChargedStay();
        fixture.Clock.UtcNow = new DateTime(2026, 5, 4, 10, 0, 0, DateTimeKind.Utc);
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        fixture.Ledger.RecordPayment(new PaymentRequest
        {
            FlatId = 1,
            Amount = 18000,
            Date = "2026-05-04",
            Method = "UPI",
            Reference = "UPI-GRACE",
            Key = "grace-pay"
        });

        fixture.Ledger.RunFees(new FeeRunRequest());
        var statement = fixture.Ledger.GetStatement(null, 1, null);

        Assert.AreEqual(0, statement.Stay!.Lines.Count(line => line.Type == LedgerTypes.LateFee));
    }

    [TestMethod]
    public void Fees_DayAfterGrace_PostsOneFixedFee()
    {
        using var fixture = ChargedStay();
        fixture.Clock.UtcNow = new DateTime(2026, 5, 5, 10, 0, 0, DateTimeKind.Utc);
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");

        var first = fixture.Ledger.RunFees(new FeeRunRequest());
        var second = fixture.Ledger.RunFees(new FeeRunRequest());
        var statement = fixture.Ledger.GetStatement(null, 1, null);

        Assert.AreEqual(ExitCode.Success, first.ExitCode);
        Assert.AreEqual(ExitCode.Success, second.ExitCode);
        Assert.AreEqual(1, statement.Stay!.Lines.Count(line => line.Type == LedgerTypes.LateFee));
        Assert.AreEqual(500, statement.Stay.Lines.Single(line => line.Type == LedgerTypes.LateFee).Amount);
    }

    [TestMethod]
    public void Fees_PaidCharge_PostsNothing()
    {
        using var fixture = ChargedStay();
        fixture.Clock.UtcNow = new DateTime(2026, 4, 4, 10, 0, 0, DateTimeKind.Utc);
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        fixture.Ledger.RecordPayment(new PaymentRequest
        {
            FlatId = 1,
            Amount = 18000,
            Date = "2026-04-04",
            Method = "CASH",
            Reference = "CASH-1",
            Key = "paid-charge"
        });
        fixture.Clock.UtcNow = new DateTime(2026, 5, 5, 10, 0, 0, DateTimeKind.Utc);

        fixture.Ledger.RunFees(new FeeRunRequest());
        var statement = fixture.Ledger.GetStatement(null, 1, null);

        Assert.AreEqual(0, statement.Stay!.Lines.Count(line => line.Type == LedgerTypes.LateFee));
    }

    [TestMethod]
    public void Fees_CommandWithFeeAmount_IsRefused()
    {
        using var fixture = ChargedStay();
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");

        var result = fixture.Ledger.RunFees(new FeeRunRequest { FeeAmount = 100 });

        Assert.AreEqual(ExitCode.InvalidInput, result.ExitCode);
    }

    [TestMethod]
    public void Ledger_RentChargeShowsRemainingAmountAndBuildingLocalStatus()
    {
        using var fixture = ChargedStay();
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        fixture.Clock.UtcNow = new DateTime(2026, 4, 30, 20, 0, 0, DateTimeKind.Utc);
        fixture.Ledger.RecordPayment(new PaymentRequest
        {
            FlatId = 1,
            Amount = 8000,
            Date = "2026-04-04",
            Method = "UPI",
            Reference = "UPI-PARTIAL",
            Key = "partial-rent"
        });

        var dueToday = fixture.Ledger.Get().Stays.Single().RentCharges.Single();
        fixture.Clock.UtcNow = new DateTime(2026, 5, 4, 18, 29, 0, DateTimeKind.Utc);
        var lastGraceDay = fixture.Ledger.Get().Stays.Single().RentCharges.Single();
        fixture.Clock.UtcNow = new DateTime(2026, 5, 4, 18, 30, 0, DateTimeKind.Utc);
        var overdue = fixture.Ledger.Get().Stays.Single().RentCharges.Single();

        Assert.AreEqual("2026-05-01", dueToday.DueDate);
        Assert.AreEqual("2026-05-04", dueToday.GraceEndsOn);
        Assert.AreEqual(10000, dueToday.AmountRemaining);
        Assert.AreEqual(RentChargeStatuses.Due, dueToday.Status);
        Assert.AreEqual(RentChargeStatuses.GracePeriod, lastGraceDay.Status);
        Assert.AreEqual(RentChargeStatuses.Overdue, overdue.Status);
    }

    [TestMethod]
    public void Fees_MidMonthMoveIn_LastGraceDay_PostsNothing()
    {
        using var fixture = MidMonthChargedStay();
        fixture.Clock.UtcNow = new DateTime(2026, 5, 18, 10, 0, 0, DateTimeKind.Utc);
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");

        fixture.Ledger.RunFees(new FeeRunRequest());
        var statement = fixture.Ledger.GetStatement(null, 2, null);

        Assert.AreEqual("2026-05-15", statement.Stay!.RentCharges.Single().DueDate);
        Assert.AreEqual(0, statement.Stay.Lines.Count(line => line.Type == LedgerTypes.LateFee));
    }

    [TestMethod]
    public void Fees_MidMonthMoveIn_DayAfterGrace_PostsOneFee()
    {
        using var fixture = MidMonthChargedStay();
        fixture.Clock.UtcNow = new DateTime(2026, 5, 19, 10, 0, 0, DateTimeKind.Utc);
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");

        fixture.Ledger.RunFees(new FeeRunRequest());
        var statement = fixture.Ledger.GetStatement(null, 2, null);

        Assert.AreEqual(1, statement.Stay!.Lines.Count(line => line.Type == LedgerTypes.LateFee));
    }

    private static AuthFixture ChargedStay()
    {
        var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        fixture.Ledger.RunRent(new RentRunRequest { Period = "2026-04" });
        return fixture;
    }

    private static AuthFixture MidMonthChargedStay()
    {
        var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Clock.UtcNow = new DateTime(2026, 4, 15, 10, 0, 0, DateTimeKind.Utc);
        fixture.SignupAndVerify(new SignupRequest
        {
            FirstName = "Neha",
            LastName = "Sharma",
            Email = "neha@example.com",
            Phone = "9123456781",
            Password = "Pass1!abcdef"
        });
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.Building.CreateFlat(new FlatRequest { Floor = "2", Number = "B-205", MonthlyRent = 16000 });
        fixture.Occupancy.DirectAssign(new DirectTenantAssignmentRequest
        {
            FlatId = 2,
            TenantEmail = "neha@example.com",
            MoveInDate = "2026-04-15",
            Reason = "Owner exception for a mid-month stay."
        });
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        fixture.Ledger.RunRent(new RentRunRequest { Period = "2026-04" });
        return fixture;
    }
}
