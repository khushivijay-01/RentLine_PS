namespace RentLine.Helpers;

public static class ComplaintNumber
{
    public static string FromId(int id) => $"COMPLAINT-{id:D2}";
}
