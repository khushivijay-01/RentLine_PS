namespace RentLine.Helpers;

public interface IClock
{
    DateTime UtcNow { get; }
}
