namespace RentLine.Helpers;

public static class RoleNames
{
    public const string Owner = "OWNER";
    public const string Manager = "MANAGER";
    public const string Guard = "GUARD";
    public const string Tenant = "TENANT";

    public static bool IsKnown(string role) =>
        role is Owner or Manager or Guard or Tenant;

    public static string NameOf(int roleId) =>
        roleId switch
        {
            RoleIds.Owner => Owner,
            RoleIds.Manager => Manager,
            RoleIds.Tenant => Tenant,
            RoleIds.Guard => Guard,
            _ => ""
        };
}
