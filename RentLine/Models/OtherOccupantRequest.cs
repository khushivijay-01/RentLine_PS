namespace RentLine.Models;

public sealed class OtherOccupantRequest
{
    public string Name { get; init; } = "";
    public string Relationship { get; init; } = "";
    public int? Age { get; init; }
}
