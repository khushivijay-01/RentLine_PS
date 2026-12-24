using RentLine.Models;

namespace RentLine.Helpers;

public static class NoticeSaved
{
    public static CommandResult Result(string savedMessage, bool emailed) =>
        CommandResult.Success(emailed ? savedMessage : savedMessage + " The notice was not sent.");
}
