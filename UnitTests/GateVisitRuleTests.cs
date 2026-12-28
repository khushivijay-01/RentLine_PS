using RentLine.Helpers;
using RentLine.Services;

namespace UnitTests;

[TestClass]
public sealed class GateVisitRuleTests
{
    [TestMethod]
    public void GateApprovalDateRule_Today_AllowsVisit()
    {
        var result = new GateApprovalDateRule().Check("2026-04-01", "2026-04-01");

        Assert.IsNull(result);
    }

    [TestMethod]
    public void GateApprovalDateRule_PastDate_IsOutdated()
    {
        var result = new GateApprovalDateRule().Check("2026-03-31", "2026-04-01");

        Assert.AreEqual(ExitCode.Refused, result!.ExitCode);
        Assert.AreEqual("This approval is outdated.", result.Message);
    }

    [TestMethod]
    public void GateCheckInOnceRule_FirstCheckIn_AllowsVisit()
    {
        var result = new GateCheckInOnceRule().Check(false);

        Assert.IsNull(result);
    }

    [TestMethod]
    public void GateCheckInOnceRule_SecondCheckIn_IsRefused()
    {
        var result = new GateCheckInOnceRule().Check(true);

        Assert.AreEqual(ExitCode.Refused, result!.ExitCode);
        Assert.AreEqual("This visitor has already checked in for this approval.", result.Message);
    }

    [TestMethod]
    public void GateCheckOutRule_AfterCheckIn_AllowsCheckout()
    {
        var result = new GateCheckOutRule().Check(true, true);

        Assert.IsNull(result);
    }

    [TestMethod]
    public void GateCheckOutRule_WithoutCheckIn_IsRefused()
    {
        var result = new GateCheckOutRule().Check(false, false);

        Assert.AreEqual(ExitCode.Refused, result!.ExitCode);
        Assert.AreEqual("Check in this visitor before check-out.", result.Message);
    }
}
