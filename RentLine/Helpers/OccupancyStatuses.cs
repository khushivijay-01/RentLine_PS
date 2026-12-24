namespace RentLine.Helpers;

public static class OccupancyStatuses
{
    public const string Pending = "PENDING";
    public const string Approved = "APPROVED";
    public const string Declined = "DECLINED";
    public const string Withdrawn = "WITHDRAWN";
    public const string MoveIn = "MOVE_IN";
    public const string MoveOut = "MOVE_OUT";
    public const string DirectAssignment = "DIRECT_ASSIGNMENT";
    public const string IdentityVerified = "VERIFIED";
    public const string IdentityRejected = "REJECTED";
    public const string IdentityBypassed = "BYPASSED";
    public const string FlatAssignedToAnotherTenant = "Flat was assigned to another tenant.";
    public const string TenantAssignedToAnotherFlat = "Tenant was assigned to another flat.";
}
