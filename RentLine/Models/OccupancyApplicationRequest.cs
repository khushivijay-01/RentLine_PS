namespace RentLine.Models;

public sealed class OccupancyApplicationRequest
{
    public int FlatId { get; init; }
    public string? TenantEmail { get; init; }
    public string DateOfBirth { get; init; } = "";
    public string Address { get; init; } = "";
    public string EmergencyContactName { get; init; } = "";
    public string EmergencyContactPhone { get; init; } = "";
    public IReadOnlyList<OtherOccupantRequest> Occupants { get; init; } = [];
    public string Occupation { get; init; } = "";
    public string NeededUntil { get; init; } = "";
    public string RequestedMoveIn { get; init; } = "";
}
