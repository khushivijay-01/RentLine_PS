namespace RentLine.Helpers;

public static class RoleIds
{
    public const int Owner = 1;
    public const int Manager = 2;
    public const int Tenant = 3;
    public const int Guard = 4;

    public static bool IsKnown(int roleId) =>
        roleId is Owner or Manager or Tenant or Guard;

    public static bool IsBelowManager(int roleId) =>
        roleId > Manager;
}
