namespace RentLine.Helpers;

public static class BuildingLimits
{
    public const int MaximumNameLength = 100;
    public const int MaximumTimeZoneLength = 100;
    public const int MinimumDueDay = 1;
    public const int MaximumDueDay = 28;
    public const int MinimumGraceDays = 0;
    public const int MaximumGraceDays = 30;
    public const int MaximumFlatFieldLength = 32;
    public const int MaximumFlatDescriptionLength = 1000;
    public const decimal MaximumPercentFee = 100;
    public const string FeeTypeFixed = "FIXED";
    public const string FeeTypePercent = "PERCENT";
    public const string FlatUnfurnished = "UNFURNISHED";
    public const string FlatSemiFurnished = "SEMI_FURNISHED";
    public const string FlatFullyFurnished = "FULLY_FURNISHED";
}
