namespace RentLine.Entities;

public sealed class EmailLogEntry
{
    public int Id { get; init; }
    public string RecipientRole { get; init; } = "";
    public string RecipientEmail { get; init; } = "";
    public string Subject { get; init; } = "";
    public string Result { get; init; } = "";
    public string SentAt { get; init; } = "";
    public int? RelatedId { get; init; }
}
