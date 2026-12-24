namespace RentLine.Entities;

public sealed class GuestApproval
{
    public int Id { get; init; }
    public int FlatId { get; init; }
    public int StayId { get; init; }
    public int TenantUserId { get; init; }
    public string GuestName { get; init; } = "";
    public string Phone { get; init; } = "";
    public string Date { get; init; } = "";
    public string FlatNumber { get; init; } = "";
}
