using RentLine.Helpers;
using RentLine.Models;

namespace UnitTests;

[TestClass]
public sealed class LedgerTests
{
    [TestMethod]
    public void RentRun_OccupiedFlat_ChargesOnceAndSkipsVacant()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.Building.CreateFlat(new FlatRequest { Floor = "2", Number = "B-205", MonthlyRent = 16000 });
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");

        var first = fixture.Ledger.RunRent(new RentRunRequest { Period = "2026-04" });
        var second = fixture.Ledger.RunRent(new RentRunRequest { Period = "2026-04" });
        var ledger = fixture.Ledger.Get();

        Assert.AreEqual(ExitCode.Success, first.ExitCode);
        Assert.AreEqual(ExitCode.Success, second.ExitCode);
        Assert.AreEqual(1, ledger.Lines.Count(line => line.Type == LedgerTypes.Charge));
        Assert.AreEqual(18000, ledger.Lines.Single(line => line.Type == LedgerTypes.Charge).Amount);
    }

    [TestMethod]
    public void RentRun_PeriodBeforeMoveIn_AddsNoCharge()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");

        var result = fixture.Ledger.RunRent(new RentRunRequest { Period = "2026-03" });
        var ledger = fixture.Ledger.Get();

        Assert.AreEqual(ExitCode.Success, result.ExitCode);
        Assert.AreEqual(0, ledger.Lines.Count(line => line.Type == LedgerTypes.Charge));
    }

    [TestMethod]
    public void Payment_SameKey_ReturnsOriginalReceiptAndKeepsCharge()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Clock.UtcNow = new DateTime(2026, 4, 4, 10, 0, 0, DateTimeKind.Utc);
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        fixture.Ledger.RunRent(new RentRunRequest { Period = "2026-04" });
        var payment = new PaymentRequest
        {
            FlatId = 1,
            Amount = 10000,
            Date = "2026-04-04",
            Method = "UPI",
            Reference = "UPI-88421",
            Key = "7c1a"
        };

        var first = fixture.Ledger.RecordPayment(payment);
        var second = fixture.Ledger.RecordPayment(payment);
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        var statement = fixture.Ledger.GetStatement(null, 1, null);

        Assert.AreEqual(ExitCode.Success, first.ExitCode);
        Assert.AreEqual(first.ReceiptNumber, second.ReceiptNumber);
        Assert.AreEqual(18000, statement.Stay!.Lines.Single(line => line.Type == LedgerTypes.Charge).Amount);
        Assert.AreEqual(8000, statement.Stay.Balance);
        Assert.IsTrue(fixture.Email.Sent.Any(mail => mail.RecipientEmail == "asha@example.com" && mail.Body.Contains("Amount received")));
        Assert.IsTrue(fixture.Email.Sent.Any(mail => mail.RecipientEmail == "owner@example.com" && mail.Subject.Contains("payment")));
        Assert.IsFalse(fixture.Email.Sent.Any(mail => mail.RecipientEmail == "guard@example.com" && mail.Subject.Contains("payment")));
    }

    [TestMethod]
    public void Payment_MissingKey_RecordsPaymentWithGeneratedKey()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Clock.UtcNow = new DateTime(2026, 4, 4, 10, 0, 0, DateTimeKind.Utc);
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        fixture.Ledger.RunRent(new RentRunRequest { Period = "2026-04" });

        var result = fixture.Ledger.RecordPayment(new PaymentRequest
        {
            FlatId = 1,
            Amount = 10000,
            Date = "2026-04-04",
            Method = "UPI",
            Reference = "UPI-88421"
        });
        var receipts = fixture.Ledger.GetReceipts();

        Assert.AreEqual(ExitCode.Success, result.ExitCode);
        Assert.AreEqual(1, receipts.Receipts.Count);
        Assert.IsFalse(string.IsNullOrWhiteSpace(receipts.Receipts[0].ReceiptNumber));
    }

    [TestMethod]
    public void Payment_UnknownMethod_IsRejected()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Clock.UtcNow = new DateTime(2026, 4, 4, 10, 0, 0, DateTimeKind.Utc);
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");

        var result = fixture.Ledger.RecordPayment(new PaymentRequest
        {
            FlatId = 1,
            Amount = 10000,
            Date = "2026-04-04",
            Method = "CHEQUE",
            Reference = "CHQ-1",
            Key = "bad-method"
        });

        Assert.AreEqual(ExitCode.InvalidInput, result.ExitCode);
    }

    [TestMethod]
    public void Payment_WithReason_SavesReasonOnTheLine()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Clock.UtcNow = new DateTime(2026, 4, 4, 10, 0, 0, DateTimeKind.Utc);
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        fixture.Ledger.RunRent(new RentRunRequest { Period = "2026-04" });
        fixture.Ledger.RecordPayment(new PaymentRequest
        {
            FlatId = 1,
            Amount = 10000,
            Date = "2026-04-04",
            Method = "CASH",
            Reference = "CASH-12",
            Reason = "April rent at the office"
        });
        var statement = fixture.Ledger.GetStatement(null, 1, null);
        var payment = statement.Stay!.Lines.Single(line => line.Type == LedgerTypes.Payment);

        Assert.AreEqual("April rent at the office", payment.Reason);
        Assert.AreEqual("CASH", statement.Stay.LastPaymentMethod);
    }

    [TestMethod]
    public void Payment_NewKey_RecordsSecondPayment()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Clock.UtcNow = new DateTime(2026, 4, 4, 10, 0, 0, DateTimeKind.Utc);
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        fixture.Ledger.RunRent(new RentRunRequest { Period = "2026-04" });
        fixture.Ledger.RecordPayment(Payment("key-1"));
        var second = fixture.Ledger.RecordPayment(Payment("key-2"));
        var statement = fixture.Ledger.GetStatement(null, 1, null);

        Assert.AreEqual(ExitCode.Success, second.ExitCode);
        Assert.AreEqual(2, statement.Stay!.Lines.Count(line => line.Type == LedgerTypes.Payment));
    }

    [TestMethod]
    public void Adjustment_WithoutReason_IsRejected()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");

        var result = fixture.Ledger.RecordAdjustment(new AdjustmentRequest { FlatId = 1, Amount = -500, Reason = "" });

        Assert.AreEqual(ExitCode.InvalidInput, result.ExitCode);
    }

    [TestMethod]
    public void Statement_OtherFlat_IsRefusedForTenant()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.Building.CreateFlat(new FlatRequest { Floor = "2", Number = "B-205", MonthlyRent = 16000 });
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");

        var result = fixture.Ledger.GetStatement(null, 2, "B-205");

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
    }

    [TestMethod]
    public void Guard_AskingForStatement_IsRefused()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("guard@example.com", "Pass1!abcdef");

        var result = fixture.Ledger.GetStatement(null, 1, null);

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
    }

    [TestMethod]
    public void Deposit_IsRecordedOnNewStayOnly()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        var deposit = fixture.Ledger.RecordDeposit(new DepositRequest { FlatId = 1, Amount = 36000, Date = "2026-04-01" });
        var statement = fixture.Ledger.GetStatement(null, 1, null);

        Assert.AreEqual(ExitCode.Success, deposit.ExitCode);
        Assert.AreEqual(1, statement.Stay!.Lines.Count(line => line.Type == LedgerTypes.DepositCollected));
        Assert.AreEqual(36000, statement.Stay.Lines.Single(line => line.Type == LedgerTypes.DepositCollected).Amount);
    }

    private static PaymentRequest Payment(string key) => new()
    {
        FlatId = 1,
        Amount = 1000,
        Date = "2026-04-04",
        Method = "UPI",
        Reference = key,
        Key = key
    };
}
