using RentLine.Models;

namespace RentLine.Services.Interfaces;

public interface IGateService
{
    GuestQueryResult GetGuests();
    ApprovedVisitorQueryResult GetApproved();
    CommandResult ApproveGuest(GuestApprovalRequest request);
    CommandResult UpdateGuest(int id, GuestApprovalRequest request);
    CommandResult DeleteGuest(int id);
    GateQueryResult GetEntries();
    CommandResult CheckIn(GateCheckInRequest request);
    CommandResult UpdateEntry(int id, GateCheckInRequest request);
    CommandResult DeleteEntry(int id);
}
