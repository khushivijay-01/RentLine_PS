using RentLine.EmailTemplates;
using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Repositories;
using RentLine.Services.Interfaces;

namespace RentLine.Services;

public sealed class RepairService : IRepairService
{
    private readonly IRepairRepository _repairs;
    private readonly IStayRepository _stays;
    private readonly IBuildingRepository _buildings;
    private readonly IBuildingStaffRepository _staff;
    private readonly IAuthService _auth;
    private readonly IAuditLogRepository _audit;
    private readonly NoticeDispatch _notices;
    private readonly IClock _clock;

    public RepairService(
        IRepairRepository repairs,
        IStayRepository stays,
        IBuildingRepository buildings,
        IBuildingStaffRepository staff,
        IAuthService auth,
        IAuditLogRepository audit,
        NoticeDispatch notices,
        IClock clock)
    {
        _repairs = repairs;
        _stays = stays;
        _buildings = buildings;
        _staff = staff;
        _auth = auth;
        _audit = audit;
        _notices = notices;
        _clock = clock;
    }

    public RepairQueryResult Get()
    {
        var actor = _auth.GetCurrentUser();
        if (actor == null) return RepairQueryResult.Fail(CommandResult.Refused("Log in to view repairs."));
        if (actor.RoleId == RoleIds.Guard)
            return RepairQueryResult.Fail(CommandResult.Refused("A guard cannot open repair amounts or assignments."));
        if (actor.RoleId == RoleIds.Tenant)
        {
            var stay = _stays.GetCurrentByTenantId(actor.Id) ?? _stays.GetStaysForTenant(actor.Id).LastOrDefault();
            return RepairQueryResult.Success(stay == null ? [] : _repairs.GetForStay(stay.Id).Select(ToView).ToList());
        }

        if (actor.RoleId is not (RoleIds.Owner or RoleIds.Manager))
            return RepairQueryResult.Fail(CommandResult.Refused("This role cannot view repairs."));
        if (actor.RoleId == RoleIds.Manager && !IsAssignedManager(actor))
            return RepairQueryResult.Fail(CommandResult.Refused("You are not assigned as a manager for this building."));
        return RepairQueryResult.Success(_repairs.GetAll().Select(ToView).ToList());
    }

    public RepairQueryResult GetById(int id)
    {
        var list = Get();
        if (list.ExitCode != ExitCode.Success) return list;
        var match = list.Repairs.Where(item => item.Id == id).ToList();
        return match.Count == 0
            ? RepairQueryResult.Fail(CommandResult.Invalid("Repair was not found."))
            : RepairQueryResult.Success(match);
    }

    public CommandResult Assign(int id, RepairAssignRequest request)
    {
        var actor = RequireManager();
        if (actor.Error != null) return actor.Error;
        var repair = _repairs.GetById(id);
        if (repair == null) return CommandResult.Invalid("Repair was not found.");
        if (string.IsNullOrWhiteSpace(request.WorkerName) || string.IsNullOrWhiteSpace(request.Phone) || string.IsNullOrWhiteSpace(request.ScheduledAt))
            return CommandResult.Invalid("Enter the worker name, phone, and scheduled time.");
        if (!PhoneNumber.HasTenDigits(request.Phone.Trim()))
            return CommandResult.Invalid("Phone number must be 10 digits.");
        if (repair.Status == RepairStatuses.Requested)
        {
            repair.Assign();
        }
        else if (repair.Status is not (RepairStatuses.Assigned or RepairStatuses.Scheduled))
        {
            return CommandResult.Refused("This repair cannot be assigned from its current status.");
        }

        _repairs.SaveAssignment(new RepairAssignment
        {
            RepairId = repair.Id,
            WorkerName = request.WorkerName.Trim(),
            Phone = request.Phone.Trim(),
            FlatNumber = repair.FlatNumber,
            ScheduledAt = request.ScheduledAt.Trim()
        }, Timestamp(), actor.User!.Email);
        _repairs.SaveStatus(repair, Timestamp(), actor.User.Email);
        _audit.Insert(actor.User.Id, "REPAIR_ASSIGN", repair.Id, Timestamp(), actor.User.Email);
        var emailed = NotifyRepair(repair, "assigned", actor.User.Email);
        return NoticeSaved.Result("Repair worker, flat, and time were saved.", emailed);
    }

    public CommandResult UpdateStatus(int id, RepairStatusRequest request)
    {
        var actor = RequireManager();
        if (actor.Error != null) return actor.Error;
        var repair = _repairs.GetById(id);
        if (repair == null) return CommandResult.Invalid("Repair was not found.");
        var next = request.Status.Trim().ToUpperInvariant();
        var moved = next switch
        {
            RepairStatuses.InProgress => repair.Start(),
            RepairStatuses.Completed => repair.Complete(),
            RepairStatuses.Scheduled => repair.Schedule(),
            _ => false
        };
        if (!moved) return CommandResult.Refused("Repair status can move only to the next step.");
        _repairs.SaveStatus(repair, Timestamp(), actor.User!.Email);
        var emailed = NotifyRepair(repair, "status updated", actor.User.Email);
        return NoticeSaved.Result("Repair status updated.", emailed);
    }

    public CommandResult Confirm(int id)
    {
        var actor = _auth.GetCurrentUser();
        if (actor == null) return CommandResult.Refused("Log in to confirm a repair.");
        if (actor.RoleId != RoleIds.Tenant) return CommandResult.Refused("Only the tenant can confirm a completed repair.");
        var repair = _repairs.GetById(id);
        if (repair == null) return CommandResult.Invalid("Repair was not found.");
        var stay = _stays.GetById(repair.StayId);
        if (stay == null || stay.TenantUserId != actor.Id)
            return CommandResult.Refused("You can confirm a repair only for your own flat.");
        if (!repair.Confirm()) return CommandResult.Refused("A repair can be confirmed only when it is completed.");
        _repairs.SaveStatus(repair, Timestamp(), actor.Email);
        var emailed = NotifyRepair(repair, "confirmed", actor.Email);
        return NoticeSaved.Result("Repair confirmed.", emailed);
    }

    public CommandResult Dispute(int id)
    {
        var actor = _auth.GetCurrentUser();
        if (actor == null) return CommandResult.Refused("Log in to dispute a repair.");
        if (actor.RoleId != RoleIds.Tenant) return CommandResult.Refused("Only the tenant can dispute a completed repair.");
        var repair = _repairs.GetById(id);
        if (repair == null) return CommandResult.Invalid("Repair was not found.");
        var stay = _stays.GetById(repair.StayId);
        if (stay == null || stay.TenantUserId != actor.Id)
            return CommandResult.Refused("You can dispute a repair only for your own flat.");
        if (!repair.Dispute()) return CommandResult.Refused("A repair can be disputed only when it is completed.");
        _repairs.SaveStatus(repair, Timestamp(), actor.Email);
        var emailed = NotifyRepair(repair, "disputed", actor.Email);
        return NoticeSaved.Result("Repair disputed and returned to in progress.", emailed);
    }

    public CommandResult Delete(int id)
    {
        var actor = _auth.GetCurrentUser();
        if (actor == null) return CommandResult.Refused("Log in to delete a repair.");
        if (actor.RoleId != RoleIds.Owner) return CommandResult.Refused("Only the owner can delete a repair.");
        var repair = _repairs.GetById(id);
        if (repair == null) return CommandResult.Invalid("Repair was not found.");
        if (!_repairs.Delete(id)) return CommandResult.Invalid("Repair was not found.");
        var emailed = NotifyRepair(repair, "deleted", actor.Email);
        return NoticeSaved.Result("Repair deleted.", emailed);
    }

    private bool NotifyRepair(Repair repair, string action, string actorEmail)
    {
        var stay = _stays.GetById(repair.StayId);
        var tenantName = stay?.TenantName ?? repair.TenantName;
        var subject = RepairNotice.Subject(repair.FlatNumber, action);
        var body = RepairNotice.Body(repair.FlatNumber, tenantName, action, repair.Status, repair.WorkerName ?? "Not assigned");
        var sent = _notices.SendOwners(subject, body, repair.Id, actorEmail);
        sent &= _notices.SendAssigned(RoleIds.Manager, subject, body, repair.Id, actorEmail);
        if (stay != null) sent &= _notices.SendUserId(stay.TenantUserId, subject, body, repair.Id, actorEmail);
        return sent;
    }

    private (User? User, CommandResult? Error) RequireManager()
    {
        var actor = _auth.GetCurrentUser();
        if (actor == null) return (null, CommandResult.Refused("Log in to assign a repair."));
        if (actor.RoleId != RoleIds.Manager) return (null, CommandResult.Refused("Only the assigned manager can assign a repair."));
        return IsAssignedManager(actor)
            ? (actor, null)
            : (null, CommandResult.Refused("You are not assigned as a manager for this building."));
    }

    private bool IsAssignedManager(User actor)
    {
        var building = _buildings.GetBuilding();
        return building != null && _staff.GetAssignments(building.Id).Any(item => item.UserId == actor.Id && item.RoleId == RoleIds.Manager);
    }

    private static RepairView ToView(Repair repair) => new()
    {
        Id = repair.Id,
        FlatId = repair.FlatId,
        ComplaintNumber = repair.ComplaintId == null ? "" : ComplaintNumber.FromId(repair.ComplaintId.Value),
        FlatNumber = repair.FlatNumber,
        TenantName = repair.TenantName,
        Category = repair.Category,
        Status = repair.Status,
        WorkerName = repair.WorkerName,
        WorkerPhone = repair.WorkerPhone,
        ScheduledAt = repair.ScheduledAt
    };

    private string Timestamp() => _clock.UtcNow.ToString("O");
}
