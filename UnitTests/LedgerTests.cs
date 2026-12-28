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
        var retry = fixture.Ledger.RecordPayment(new PaymentRequest
        {
            FlatId = 1,
            Amount = 10000,
            Date = "2026-04-04",
            Method = "UPI",
            Reference = "UPI-88421"
        });
        var receipts = fixture.Ledger.GetReceipts();
        var statement = fixture.Ledger.GetStatement(null, 1, null);

        Assert.AreEqual(ExitCode.Success, result.ExitCode);
        Assert.AreEqual(result.ReceiptNumber, retry.ReceiptNumber);
        Assert.AreEqual(1, receipts.Receipts.Count);
        Assert.AreEqual(1, statement.Stay!.Lines.Count(line => line.Type == LedgerTypes.Payment));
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
        Assert.AreEqual(0, statement.Stay.Balance);
    }

    [TestMethod]
    public void Deposit_ApplyAfterMoveOut_SettlesRentAndDamageAndLeavesRefund()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        fixture.Ledger.RecordDeposit(new DepositRequest { FlatId = 1, Amount = 36000, Date = "2026-04-01" });
        fixture.Ledger.RunRent(new RentRunRequest { Period = "2026-04" });
        fixture.Occupancy.RequestMoveOut(new MoveOutRequestDto { FlatId = 1, MoveOutDate = "2026-04-01" });
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        var requestId = fixture.Occupancy.Get().MoveOutRequests.Single().RequestId;
        fixture.Occupancy.ApproveMoveOut(requestId, new MoveOutDecisionRequest
        {
            MoveOutDate = "2026-04-01",
            DamageAmount = 1500,
            Note = "Broken bedroom latch"
        });
        var stayId = fixture.Ledger.Get().Stays.Single(stay => stay.FlatNumber == "B-204").StayId;

        var applied = fixture.Ledger.ApplyDeposit(stayId);
        var statement = fixture.Ledger.GetStatement(stayId, null, null);

        Assert.AreEqual(ExitCode.Success, applied.ExitCode);
        Assert.AreEqual(1, statement.Stay!.Lines.Count(line => line.Type == LedgerTypes.DepositCollected));
        Assert.AreEqual(36000, statement.Stay.Lines.Single(line => line.Type == LedgerTypes.DepositCollected).Amount);
        Assert.AreEqual(0, statement.Stay.RentCharges.Single().AmountRemaining);
        Assert.AreEqual(-16500, statement.Stay.Balance);
    }

    [TestMethod]
    public void Payment_BuildingLocalDate_AllowsTodayAfterUtcMidnight()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Clock.UtcNow = new DateTime(2026, 4, 1, 20, 0, 0, DateTimeKind.Utc);
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        fixture.Ledger.RunRent(new RentRunRequest { Period = "2026-04" });

        var allowed = fixture.Ledger.RecordPayment(new PaymentRequest
        {
            FlatId = 1,
            Amount = 1000,
            Date = "2026-04-02",
            Method = "UPI",
            Reference = "UPI-LOCAL",
            Key = "local-today"
        });
        var future = fixture.Ledger.RecordPayment(new PaymentRequest
        {
            FlatId = 1,
            Amount = 1000,
            Date = "2026-04-03",
            Method = "UPI",
            Reference = "UPI-FUTURE",
            Key = "local-future"
        });

        Assert.AreEqual(ExitCode.Success, allowed.ExitCode);
        Assert.AreEqual(ExitCode.InvalidInput, future.ExitCode);
    }

    [TestMethod]
    public void Payment_MissingKey_RetryAfterMoveOut_ReturnsOriginalReceipt()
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
            Reference = "UPI-RETRY"
        };
        var first = fixture.Ledger.RecordPayment(payment);
        fixture.Occupancy.RequestMoveOut(new MoveOutRequestDto { FlatId = 1, MoveOutDate = "2026-04-04" });
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        var requestId = fixture.Occupancy.Get().MoveOutRequests.Single().RequestId;
        fixture.Occupancy.ApproveMoveOut(requestId, new MoveOutDecisionRequest { MoveOutDate = "2026-04-04" });
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");

        var retry = fixture.Ledger.RecordPayment(payment);

        Assert.AreEqual(ExitCode.Success, first.ExitCode);
        Assert.AreEqual(first.ReceiptNumber, retry.ReceiptNumber);
    }

    [TestMethod]
    public void Payment_TwoUnpaidMonthsAndLateFee_PaysOldestChargeBeforeFee()
    {
        using var fixture = WorkflowFixture.OccupiedFlat();
        fixture.Auth.Login("manager@example.com", "Pass1!abcdef");
        fixture.Ledger.RunRent(new RentRunRequest { Period = "2026-04" });
        fixture.Clock.UtcNow = new DateTime(2026, 5, 5, 10, 0, 0, DateTimeKind.Utc);
        fixture.Ledger.RunFees(new FeeRunRequest());
        fixture.Ledger.RunRent(new RentRunRequest { Period = "2026-05" });

        var paid = fixture.Ledger.RecordPayment(new PaymentRequest
        {
            FlatId = 1,
            Amount = 18500,
            Date = "2026-05-05",
            Method = "UPI",
            Reference = "UPI-ALLOC",
            Key = "alloc-1"
        });
        var statement = fixture.Ledger.GetStatement(null, 1, null);
        var april = statement.Stay!.RentCharges.Single(charge => charge.Period == "2026-04");
        var may = statement.Stay.RentCharges.Single(charge => charge.Period == "2026-05");

        Assert.AreEqual(ExitCode.Success, paid.ExitCode);
        Assert.AreEqual(0, april.AmountRemaining);
        Assert.AreEqual(17500, may.AmountRemaining);
        Assert.AreEqual(500, statement.Stay.Lines.Single(line => line.Type == LedgerTypes.LateFee).Amount);
        Assert.AreEqual(18000, statement.Stay.Balance);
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
