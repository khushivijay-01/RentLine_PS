using RentLine.Helpers;

namespace UnitTests;

public sealed class FakeClock : IClock
{
    public DateTime UtcNow { get; set; } = new(2026, 4, 1, 10, 0, 0, DateTimeKind.Utc);
}
