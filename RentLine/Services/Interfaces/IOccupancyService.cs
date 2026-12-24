using RentLine.Models;

namespace RentLine.Services.Interfaces;

public interface IOccupancyService
{
    OccupancyResult Get();
    CommandResult SubmitApplication(OccupancyApplicationRequest request);
    OccupancyApplicationQueryResult GetApplication(int requestId);
    CommandResult WithdrawApplication(int requestId);
    CommandResult MarkIdentityChecked(int requestId, IdentityCheckRequest request);
    CommandResult ApproveApplication(int requestId, OccupancyDecisionRequest request);
    CommandResult DeclineApplication(int requestId, OccupancyDecisionRequest request);
    CommandResult DirectAssign(DirectTenantAssignmentRequest request);
    CommandResult RequestMoveOut(MoveOutRequestDto request);
    MoveOutQueryResult GetMoveOuts();
    MoveOutQueryResult GetMoveOut(int requestId);
    CommandResult UpdateMoveOut(int requestId, MoveOutRequestDto request);
    CommandResult WithdrawMoveOut(int requestId);
    CommandResult ApproveMoveOut(int requestId, MoveOutDecisionRequest request);
    CommandResult DeclineMoveOut(int requestId, MoveOutDecisionRequest request);
}
