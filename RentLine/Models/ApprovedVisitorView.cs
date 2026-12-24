namespace RentLine.Models;

public sealed class ApprovedVisitorView
{
    public int Id { get; init; }
    public string Kind { get; init; } = "";
    public string Name { get; init; } = "";
    public string Phone { get; init; } = "";
    public string FlatNumber { get; init; } = "";
    public string Date { get; init; } = "";
    public bool Inside { get; init; }
    public string Status { get; init; } = "";
    public bool CanCheckIn { get; init; }
    public bool CanCheckOut { get; init; }
}
