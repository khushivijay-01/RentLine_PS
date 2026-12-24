using System.Globalization;
using RentLine.EmailTemplates;
using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Repositories;
using RentLine.Services.Interfaces;

namespace RentLine.Services;

public sealed class VisitorLogService : IVisitorLogService
{
    private readonly IVisitorLogRepository _logs;
    private readonly IBuildingRepository _buildings;
    private readonly IBuildingStaffRepository _staff;
    private readonly IAuthService _auth;
    private readonly NoticeDispatch _notices;
    private readonly IClock _clock;

    public VisitorLogService(
        IVisitorLogRepository logs,
        IBuildingRepository buildings,
        IBuildingStaffRepository staff,
        IAuthService auth,
        NoticeDispatch notices,
        IClock clock)
    {
        _logs = logs;
        _buildings = buildings;
        _staff = staff;
        _auth = auth;
        _notices = notices;
        _clock = clock;
    }

    public VisitorLogQueryResult Get()
    {
        var actor = _auth.GetCurrentUser();
        if (actor == null) return VisitorLogQueryResult.Fail(CommandResult.Refused("Log in to view the visitor register."));
        if (actor.RoleId is not (RoleIds.Owner or RoleIds.Manager or RoleIds.Guard))
            return VisitorLogQueryResult.Fail(CommandResult.Refused("This role cannot view the visitor register."));
        if (actor.RoleId == RoleIds.Guard)
        {
            var assigned = RequireAssignedGuard(actor);
            if (assigned != null) return VisitorLogQueryResult.Fail(assigned);
        }

        return VisitorLogQueryResult.Success(_logs.GetAll().Select(ToView).ToList());
    }

    public CommandResult Record(VisitorLogRequest request)
    {
        var actor = _auth.GetCurrentUser();
        var refused = RequireGuardWriter(actor);
        if (refused != null) return refused;
        var invalid = Validate(request, out var checkedInAt, out var checkedOutAt);
        if (invalid != null) return invalid;

        var building = _buildings.GetBuilding()!;
        _logs.Insert(new VisitorLog
        {
            BuildingId = building.Id,
            PersonName = request.PersonName.Trim(),
            Phone = request.Phone.Trim(),
            CheckedInAt = checkedInAt,
            CheckedOutAt = checkedOutAt,
            GuardUserId = actor!.Id
        }, Timestamp(), actor.Email);
        var emailed = NotifyVisitor(request.PersonName.Trim(), request.Phone.Trim(), "saved", checkedInAt, checkedOutAt, actor.Email);
        return NoticeSaved.Result("Visitor entry saved.", emailed);
    }

    public CommandResult Update(int id, VisitorLogRequest request)
    {
        var actor = _auth.GetCurrentUser();
        var refused = RequireGuardWriter(actor);
        if (refused != null) return refused;
        var existing = _logs.GetById(id);
        if (existing == null) return CommandResult.Invalid("Visitor entry was not found.");
        var invalid = Validate(request, out var checkedInAt, out var checkedOutAt);
        if (invalid != null) return invalid;

        if (!_logs.Update(new VisitorLog
        {
            Id = id,
            PersonName = request.PersonName.Trim(),
            Phone = request.Phone.Trim(),
            CheckedInAt = checkedInAt,
            CheckedOutAt = checkedOutAt
        }, Timestamp(), actor!.Email))
            return CommandResult.Invalid("Visitor entry was not found.");
        var emailed = NotifyVisitor(request.PersonName.Trim(), request.Phone.Trim(), "updated", checkedInAt, checkedOutAt, actor.Email);
        return NoticeSaved.Result("Visitor entry updated.", emailed);
    }

    private bool NotifyVisitor(string personName, string phone, string action, string checkedInAt, string checkedOutAt, string actorEmail)
    {
        var subject = VisitorNotice.Subject(action);
        var body = VisitorNotice.Body(personName, phone, action, checkedInAt, checkedOutAt);
        var sent = _notices.SendOwners(subject, body, 0, actorEmail);
        sent &= _notices.SendAssigned(RoleIds.Manager, subject, body, 0, actorEmail);
        sent &= _notices.SendAssigned(RoleIds.Guard, subject, body, 0, actorEmail);
        return sent;
    }

    private CommandResult? RequireGuardWriter(User? actor)
    {
        if (actor == null) return CommandResult.Refused("Log in to record a visitor.");
        if (actor.RoleId != RoleIds.Guard) return CommandResult.Refused("Only the assigned guard can record a visitor.");
        return RequireAssignedGuard(actor);
    }

    private CommandResult? RequireAssignedGuard(User actor)
    {
        var building = _buildings.GetBuilding();
        if (building == null) return CommandResult.Refused("The building is not set up yet.");
        return _staff.GetAssignments(building.Id).Any(item => item.UserId == actor.Id && item.RoleId == RoleIds.Guard)
            ? null
            : CommandResult.Refused("You are not assigned as a guard for this building.");
    }

    private static CommandResult? Validate(VisitorLogRequest request, out string checkedInAt, out string checkedOutAt)
    {
        checkedInAt = "";
        checkedOutAt = "";
        if (string.IsNullOrWhiteSpace(request.PersonName) || request.PersonName.Trim().Length > VisitorLogLimits.MaximumNameLength)
            return CommandResult.Invalid("Enter the visitor name.");
        if (!PhoneNumber.HasTenDigits(request.Phone.Trim()))
            return CommandResult.Invalid("Phone number must be 10 digits.");
        if (!TryTime(request.CheckedInAt, out var checkIn))
            return CommandResult.Invalid("Enter a valid check-in time.");
        checkedInAt = checkIn.ToUniversalTime().ToString("O");
        if (string.IsNullOrWhiteSpace(request.CheckedOutAt)) return null;
        if (!TryTime(request.CheckedOutAt, out var checkOut))
            return CommandResult.Invalid("Enter a valid check-out time.");
        if (checkOut < checkIn)
            return CommandResult.Invalid("Check-out time must be after check-in time.");
        checkedOutAt = checkOut.ToUniversalTime().ToString("O");
        return null;
    }

    private static bool TryTime(string? value, out DateTime time) =>
        DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out time);

    private static VisitorLogView ToView(VisitorLog log) => new()
    {
        Id = log.Id,
        PersonName = log.PersonName,
        Phone = log.Phone,
        CheckedInAt = log.CheckedInAt,
        CheckedOutAt = log.CheckedOutAt,
        GuardName = log.GuardName
    };

    private string Timestamp() => _clock.UtcNow.ToString("O");
}
