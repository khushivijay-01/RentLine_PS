namespace RentLine.Models;

public sealed class MoveOutRequestDto
{
    public int FlatId { get; init; }
    public string MoveOutDate { get; init; } = "";
}
