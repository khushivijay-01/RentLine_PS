namespace RentLine.Models;

public sealed class VisitorLogView
{
    public int Id { get; init; }
    public string PersonName { get; init; } = "";
    public string Phone { get; init; } = "";
    public string CheckedInAt { get; init; } = "";
    public string CheckedOutAt { get; init; } = "";
    public string GuardName { get; init; } = "";
}
