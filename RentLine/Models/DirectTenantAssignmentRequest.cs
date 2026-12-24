namespace RentLine.Models;

public sealed class DirectTenantAssignmentRequest
{
    public int FlatId { get; init; }
    public string TenantEmail { get; init; } = "";
    public string MoveInDate { get; init; } = "";
    public string Reason { get; init; } = "";
}
