using System.Globalization;
using RentLine.EmailTemplates;
using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Repositories;
using RentLine.Services.Interfaces;

namespace RentLine.Services;

public sealed class DueReminderService : IDueReminderService
{
    private readonly IBuildingRepository _buildings;
    private readonly IStayRepository _stays;
    private readonly ILedgerRepository _ledger;
    private readonly IUserRepository _users;
    private readonly IBuildingStaffRepository _staff;
    private readonly IEmailLogRepository _emailLog;
    private readonly OldestOpenChargeAllocation _allocation;
    private readonly NoticeDispatch _notices;
    private readonly IClock _clock;

    public DueReminderService(
        IBuildingRepository buildings,
        IStayRepository stays,
        ILedgerRepository ledger,
        IUserRepository users,
        IBuildingStaffRepository staff,
        IEmailLogRepository emailLog,
        OldestOpenChargeAllocation allocation,
        NoticeDispatch notices,
        IClock clock)
    {
        _buildings = buildings;
        _stays = stays;
        _ledger = ledger;
        _users = users;
        _staff = staff;
        _emailLog = emailLog;
        _allocation = allocation;
        _notices = notices;
        _clock = clock;
    }

    public void SendDueReminders()
    {
        var building = _buildings.GetBuilding();
        if (building == null) return;

        var today = BuildingBillingCalendar.LocalDate(building, _clock.UtcNow);
        foreach (var stay in _stays.GetCurrentStays())
            SendStayReminders(stay, building.Id, today);
    }

    private void SendStayReminders(Stay stay, int buildingId, DateTime today)
    {
        var lines = _ledger.GetLines(stay.Id);
        foreach (var charge in lines.Where(line => line.Type == LedgerTypes.Charge))
        {
            if (!BuildingBillingCalendar.TryGetDueDate(charge.Period, stay.MoveIn, out var dueDate)) continue;
            if (today < dueDate) continue;
            var open = _allocation.OpenAmount(charge, lines);
            if (open <= 0) continue;
            SendChargeReminder(stay, buildingId, charge, dueDate, open);
        }
    }

    private void SendChargeReminder(Stay stay, int buildingId, LedgerLine charge, DateTime dueDate, decimal open)
    {
        var dueDateText = dueDate.ToString(LedgerLimits.DateFormat, CultureInfo.InvariantCulture);
        var subject = DueReminderNotice.Subject(stay.FlatNumber, dueDateText);
        var body = DueReminderNotice.Body(stay.FlatNumber, stay.TenantName, charge.Period ?? "", dueDateText, open);
        SendUserIfNew(stay.TenantUserId, subject, body, charge.Id);
        foreach (var owner in _users.GetAll().Where(user => user.RoleId == RoleIds.Owner && user.Verified))
            SendUserIfNew(owner.Id, subject, body, charge.Id);
        foreach (var assignment in _staff.GetAssignments(buildingId).Where(item => item.RoleId == RoleIds.Manager))
            SendUserIfNew(assignment.UserId, subject, body, charge.Id);
    }

    private void SendUserIfNew(int userId, string subject, string body, int relatedId)
    {
        var user = _users.GetById(userId);
        if (user == null || !user.Verified) return;
        if (_emailLog.HasSentNotice(user.Email, subject)) return;
        _notices.SendUser(user, subject, body, relatedId, DueReminderLimits.SystemActor);
    }
}
