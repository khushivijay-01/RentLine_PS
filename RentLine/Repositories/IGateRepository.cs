using RentLine.Entities;

namespace RentLine.Repositories;

public interface IGateRepository
{
    int InsertGuest(GuestApproval approval, string now, string actor);
    GuestApproval? GetGuest(int id);
    IReadOnlyList<GuestApproval> GetGuests(int? tenantUserId);
    GuestApproval? FindApproval(int flatId, string guestName, string date);
    bool UpdateGuest(int id, string guestName, string phone, string date, string now, string actor);
    bool DeleteGuest(int id);
    int InsertEntry(GateEntry entry, string actor);
    GateEntry? GetEntry(int id);
    IReadOnlyList<GateEntry> GetEntries();
    IReadOnlyList<GateEntry> GetEntriesForFlat(int flatId);
    bool UpdateEntry(int id, string personName, string kind, string direction, string now, string actor);
    bool DeleteEntry(int id);
}
