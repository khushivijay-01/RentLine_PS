namespace RentLine.Helpers;

public static class GateKinds
{
    public const string Guest = "GUEST";
    public const string Worker = "WORKER";
    public const string In = "IN";
    public const string Out = "OUT";

    public static bool IsKnown(string kind) => kind is Guest or Worker;
}
