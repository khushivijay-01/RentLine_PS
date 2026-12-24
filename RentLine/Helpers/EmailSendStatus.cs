namespace RentLine.Helpers;

public static class EmailSendStatus
{
    public const string Sent = "SENT";
    public const string Failed = "FAILED";

    public static string From(bool sent) => sent ? Sent : Failed;
}
