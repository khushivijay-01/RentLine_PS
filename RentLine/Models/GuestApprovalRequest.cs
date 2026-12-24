namespace RentLine.Models;

public sealed class GuestApprovalRequest
{
    public string GuestName { get; init; } = "";
    public string Phone { get; init; } = "";
    public string Date { get; init; } = "";
}
