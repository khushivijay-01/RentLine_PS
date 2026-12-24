using RentLine.Models;

namespace RentLine.Services.Interfaces;

public interface IOccupancyService
{
    OccupancyResult Get();
    CommandResult SubmitApplication(OccupancyApplicationRequest request);
    CommandResult MarkIdentityChecked(int requestId, IdentityCheckRequest request);
    CommandResult ApproveApplication(int requestId, OccupancyDecisionRequest request);
    CommandResult DeclineApplication(int requestId, OccupancyDecisionRequest request);
    CommandResult DirectAssign(DirectTenantAssignmentRequest request);
}
