namespace RentLine.Repositories;

public enum OccupancyWriteResult
{
    Success,
    NotFound,
    NotPending,
    FlatOccupied,
    TenantAlreadyHasStay,
    ApplicationNotVerified
}
