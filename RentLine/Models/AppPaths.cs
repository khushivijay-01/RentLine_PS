namespace RentLine.Models;

public sealed class AppPaths
{
    public string DatabasePath { get; init; } = "";
    public string SessionPath { get; init; } = "";
    public string OutboxPath { get; init; } = "";

    public static AppPaths FromDirectory(string directory)
    {
        return new AppPaths
        {
            DatabasePath = Path.Combine(directory, "rentline.db"),
            SessionPath = Path.Combine(directory, "rentline.session"),
            OutboxPath = Path.Combine(directory, "rentline-outbox.txt")
        };
    }
}
