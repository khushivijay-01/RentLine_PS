namespace RentLine.Models;

public sealed class GuestApprovalView
{
    public int Id { get; init; }
    public string FlatNumber { get; init; } = "";
    public string GuestName { get; init; } = "";
    public string Phone { get; init; } = "";
    public string Date { get; init; } = "";
}
