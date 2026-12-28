namespace RentLine.Helpers;

public sealed class TextPrompt
{
    public string Read(string label, string? existing)
    {
        if (!string.IsNullOrWhiteSpace(existing))
        {
            return existing.Trim();
        }

        Console.Write(label);
        return Console.ReadLine()?.Trim() ?? "";
    }
}
