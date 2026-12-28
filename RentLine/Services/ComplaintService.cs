using RentLine.EmailTemplates;
using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Models;
using RentLine.Repositories;
using RentLine.Services.Interfaces;

namespace RentLine.Services;

public sealed class ComplaintService : IComplaintService
{
    private readonly IComplaintRepository _complaints;
    private readonly IRepairRepository _repairs;
    private readonly IStayRepository _stays;
    private readonly IBuildingRepository _buildings;
    private readonly IBuildingStaffRepository _staff;
    private readonly IUserRepository _users;
    private readonly IAuthService _auth;
    private readonly CurrentTenantRule _tenantRule;
    private readonly DuplicateComplaintRule _duplicateRule;
    private readonly ComplaintCloseRule _closeRule;
    private readonly NoticeSender _notices;
    private readonly NoticeDispatch _dispatch;
    private readonly IClock _clock;

    public ComplaintService(
        IComplaintRepository complaints,
        IRepairRepository repairs,
        IStayRepository stays,
        IBuildingRepository buildings,
        IBuildingStaffRepository staff,
        IUserRepository users,
        IAuthService auth,
        CurrentTenantRule tenantRule,
        DuplicateComplaintRule duplicateRule,
        ComplaintCloseRule closeRule,
        NoticeSender notices,
        NoticeDispatch dispatch,
        IClock clock)
    {
        _complaints = complaints;
        _repairs = repairs;
        _stays = stays;
        _buildings = buildings;
        _staff = staff;
        _users = users;
        _auth = auth;
        _tenantRule = tenantRule;
        _duplicateRule = duplicateRule;
        _closeRule = closeRule;
        _notices = notices;
        _dispatch = dispatch;
        _clock = clock;
    }

    public ComplaintQueryResult Get()
    {
        var actor = _auth.GetCurrentUser();
        if (actor == null) return ComplaintQueryResult.Fail(CommandResult.Refused("Log in to view complaints."));
        if (actor.RoleId == RoleIds.Tenant)
        {
            var stay = _stays.GetCurrentByTenantId(actor.Id) ?? _stays.GetStaysForTenant(actor.Id).LastOrDefault();
            if (stay == null) return ComplaintQueryResult.Success([]);
            return ComplaintQueryResult.Success(ToViews(_complaints.GetForStay(stay.Id), _repairs.GetForStay(stay.Id)));
        }

        if (actor.RoleId is not (RoleIds.Owner or RoleIds.Manager or RoleIds.Guard))
            return ComplaintQueryResult.Fail(CommandResult.Refused("This role cannot view complaints."));
        var staffRefused = RequireAssignedStaff(actor);
        if (staffRefused != null) return ComplaintQueryResult.Fail(staffRefused);
        return ComplaintQueryResult.Success(ToViews(_complaints.GetAll(), _repairs.GetAll()));
    }

    public ComplaintQueryResult GetById(int id)
    {
        var list = Get();
        if (list.ExitCode != ExitCode.Success) return list;
        var match = list.Complaints.Where(item => item.Id == id).ToList();
        return match.Count == 0
            ? ComplaintQueryResult.Fail(CommandResult.Invalid("Complaint was not found."))
            : ComplaintQueryResult.Success(match);
    }

    public CommandResult Submit(ComplaintRequest request)
    {
        var actor = _auth.GetCurrentUser();
        var refused = _tenantRule.Check(actor);
        if (refused != null) return refused;
        var stay = _stays.GetCurrentByTenantId(actor!.Id);
        if (stay == null) return CommandResult.Refused("You can submit a complaint only for the flat you occupy.");

        var category = request.Category.Trim().ToUpperInvariant();
        if (!ComplaintCategories.IsKnown(category)) return CommandResult.Invalid("Choose a known complaint category.");
        if (string.IsNullOrWhiteSpace(request.Description) || request.Description.Trim().Length > ComplaintLimits.MaximumDescriptionLength)
            return CommandResult.Invalid("Enter a complaint description.");

        var since = _clock.UtcNow.AddDays(-ComplaintCategories.DuplicateWindowDays).ToString("O");
        var duplicate = _duplicateRule.FindMatch(_complaints.FindOpenDuplicate(stay.FlatId, category, since));
        var submittedAt = Timestamp();
        var complaint = new Complaint
        {
            StayId = stay.Id,
            FlatId = stay.FlatId,
            Category = category,
            Description = request.Description.Trim(),
            Status = duplicate == null ? ComplaintCategories.Open : ComplaintCategories.Linked,
            LinkedComplaintId = duplicate?.Id,
            SubmittedAt = submittedAt,
            FlatNumber = stay.FlatNumber,
            TenantName = stay.TenantName,
            TenantEmail = stay.TenantEmail
        };
        var id = _complaints.Insert(complaint, actor.Email);
        var saved = _complaints.GetById(id)!;

        if (duplicate != null)
            return CommandResult.Success($"{ComplaintNumber.FromId(saved.Id)} was linked to {ComplaintNumber.FromId(duplicate.Id)} from the last 7 days. No second email was sent.");

        if (category == ComplaintCategories.Maintenance)
        {
            _repairs.Insert(new Repair(0, stay.Id, stay.FlatId, id, category, RepairStatuses.Requested), submittedAt, actor.Email);
        }

        var emailed = Notify(saved);
        emailed &= NotifyTenant(saved, "saved");
        return CommandResult.Success(emailed
            ? $"{ComplaintNumber.FromId(saved.Id)} saved and notices sent."
            : $"{ComplaintNumber.FromId(saved.Id)} saved. The notice was not sent.");
    }

    public CommandResult Update(int id, ComplaintRequest request)
    {
        var actor = _auth.GetCurrentUser();
        if (actor == null) return CommandResult.Refused("Log in to update a complaint.");
        return CommandResult.Refused("A complaint cannot be edited.");
    }

    public CommandResult ChangeStatus(int id, ComplaintStatusRequest request)
    {
        var actor = _auth.GetCurrentUser();
        if (actor == null) return CommandResult.Refused("Log in to update a complaint.");
        if (actor.RoleId is not (RoleIds.Owner or RoleIds.Manager))
            return CommandResult.Refused("Only the owner or assigned manager can process a complaint.");
        var staffRefused = RequireAssignedStaff(actor);
        if (staffRefused != null) return staffRefused;

        var status = request.Status.Trim().ToUpperInvariant();
        if (status is not (ComplaintCategories.InProgress or ComplaintCategories.Closed))
            return CommandResult.Invalid("Set the complaint to IN_PROGRESS or CLOSED.");
        if (actor.RoleId == RoleIds.Owner && status != ComplaintCategories.Closed)
            return CommandResult.Refused("The owner can close a complaint.");

        var complaint = _complaints.GetById(id);
        if (complaint == null) return CommandResult.Invalid("Complaint was not found.");
        if (complaint.Status == ComplaintCategories.Closed)
            return CommandResult.Refused("A closed complaint cannot be changed.");
        if (status == ComplaintCategories.InProgress && complaint.Status == ComplaintCategories.InProgress)
            return CommandResult.Refused("This complaint is already in progress.");
        if (status == ComplaintCategories.Closed)
        {
            var closeRefused = _closeRule.Check(_repairs.GetByComplaintId(complaint.Id));
            if (closeRefused != null) return closeRefused;
        }
        if (!_complaints.Update(id, complaint.Category, complaint.Description, status, Timestamp(), actor.Email))
            return CommandResult.Invalid("Complaint was not found.");

        var updated = _complaints.GetById(id)!;
        var action = status == ComplaintCategories.Closed ? "closed" : "in progress";
        var emailed = NotifyUpdate(updated, action, actor.Email);
        return NoticeSaved.Result(status == ComplaintCategories.Closed
            ? "Complaint closed."
            : "Complaint marked in progress.", emailed);
    }

    public CommandResult Delete(int id)
    {
        var actor = _auth.GetCurrentUser();
        if (actor == null) return CommandResult.Refused("Log in to delete a complaint.");
        return CommandResult.Refused("A complaint cannot be deleted.");
    }

    private bool Notify(Complaint complaint)
    {
        var sent = true;
        foreach (var owner in _users.GetAll().Where(user => user.RoleId == RoleIds.Owner && user.Verified))
            sent &= _notices.SendComplaint(owner, complaint);

        var building = _buildings.GetBuilding();
        if (building != null)
        {
            foreach (var assignment in _staff.GetAssignments(building.Id))
            {
                var user = _users.GetById(assignment.UserId);
                if (user == null || !user.Verified) continue;
                if (assignment.RoleId == RoleIds.Guard
                    || (assignment.RoleId == RoleIds.Manager && complaint.Category == ComplaintCategories.Maintenance))
                    sent &= _notices.SendComplaint(user, complaint);
            }
        }

        return sent;
    }

    private bool NotifyTenant(Complaint complaint, string action)
    {
        var tenant = _users.GetByEmail(complaint.TenantEmail);
        if (tenant == null) return true;
        return _dispatch.SendUser(
            tenant,
            ComplaintUpdateNotice.Subject(complaint.FlatNumber, action),
            ComplaintUpdateNotice.Body(ComplaintNumber.FromId(complaint.Id), complaint.FlatNumber, complaint.TenantName, complaint.Category, complaint.Description, action),
            complaint.Id,
            complaint.TenantEmail);
    }

    private bool NotifyUpdate(Complaint complaint, string action, string actorEmail)
    {
        var subject = ComplaintUpdateNotice.Subject(complaint.FlatNumber, action);
        var body = ComplaintUpdateNotice.Body(ComplaintNumber.FromId(complaint.Id), complaint.FlatNumber, complaint.TenantName, complaint.Category, complaint.Description, action);
        var sent = _dispatch.SendOwners(subject, body, complaint.Id, actorEmail);
        sent &= _dispatch.SendAssigned(RoleIds.Guard, subject, body, complaint.Id, actorEmail);
        sent &= _dispatch.SendAssigned(RoleIds.Manager, subject, body, complaint.Id, actorEmail);
        sent &= NotifyTenant(complaint, action);
        return sent;
    }

    private static List<ComplaintView> ToViews(IReadOnlyList<Complaint> complaints, IReadOnlyList<Repair> repairs)
    {
        var repairsByComplaintId = repairs
            .Where(repair => repair.ComplaintId != null)
            .GroupBy(repair => repair.ComplaintId!.Value)
            .ToDictionary(group => group.Key, group => group.First());
        return complaints.Select(complaint => ToView(complaint, RepairStatusFor(complaint, repairsByComplaintId))).ToList();
    }

    private static string RepairStatusFor(Complaint complaint, IReadOnlyDictionary<int, Repair> repairsByComplaintId)
    {
        var complaintId = complaint.LinkedComplaintId ?? complaint.Id;
        return repairsByComplaintId.TryGetValue(complaintId, out var repair) ? repair.Status : "";
    }

    private static ComplaintView ToView(Complaint complaint, string repairStatus) => new()
    {
        Id = complaint.Id,
        ComplaintNumber = ComplaintNumber.FromId(complaint.Id),
        FlatId = complaint.FlatId,
        FlatNumber = complaint.FlatNumber,
        TenantName = complaint.TenantName,
        Category = complaint.Category,
        Description = complaint.Description,
        Status = complaint.Status,
        RepairStatus = repairStatus,
        LinkedComplaintId = complaint.LinkedComplaintId,
        SubmittedAt = complaint.SubmittedAt,
        ModifiedAt = complaint.ModifiedAt
    };

    private CommandResult? RequireAssignedStaff(User actor)
    {
        if (actor.RoleId is not (RoleIds.Manager or RoleIds.Guard)) return null;
        var building = _buildings.GetBuilding();
        if (building == null) return CommandResult.Refused("The building is not set up yet.");
        if (_staff.GetAssignments(building.Id).Any(item => item.UserId == actor.Id && item.RoleId == actor.RoleId))
            return null;
        return actor.RoleId == RoleIds.Guard
            ? CommandResult.Refused("You are not assigned as a guard for this building.")
            : CommandResult.Refused("You are not assigned as a manager for this building.");
    }

    private string Timestamp() => _clock.UtcNow.ToString("O");
}
