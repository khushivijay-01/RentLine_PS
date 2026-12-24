using RentLine.Services;

namespace UnitTests;

[TestClass]
public sealed class BuildingBillingCalendarTests
{
    [TestMethod]
    public void TryGetDueDate_MoveInOnTheFifteenth_IsTheFifteenthOfTheNextMonth()
    {
        var found = BuildingBillingCalendar.TryGetDueDate("2026-04", "2026-04-15", out var dueDate);

        Assert.IsTrue(found);
        Assert.AreEqual(new DateTime(2026, 5, 15), dueDate);
    }

    [TestMethod]
    public void TryGetDueDate_MoveInOnTheThirtyFirst_UsesTheLastDayOfAShortMonth()
    {
        var found = BuildingBillingCalendar.TryGetDueDate("2026-01", "2026-01-31", out var dueDate);

        Assert.IsTrue(found);
        Assert.AreEqual(new DateTime(2026, 2, 28), dueDate);
    }

    [TestMethod]
    public void StayWasOccupiedInPeriod_MoveInAfterThePeriod_ReturnsFalse()
    {
        Assert.IsFalse(BuildingBillingCalendar.StayWasOccupiedInPeriod("2026-04-15", "2026-03"));
    }

    [TestMethod]
    public void StayWasOccupiedInPeriod_MoveInDuringThePeriod_ReturnsTrue()
    {
        Assert.IsTrue(BuildingBillingCalendar.StayWasOccupiedInPeriod("2026-04-15", "2026-04"));
    }
}
