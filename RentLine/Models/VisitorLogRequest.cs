namespace RentLine.Models;

public sealed class VisitorLogRequest
{
    public string PersonName { get; init; } = "";
    public string Phone { get; init; } = "";
    public string CheckedInAt { get; init; } = "";
    public string CheckedOutAt { get; init; } = "";
}
