using RentLine.Helpers;

namespace RentLine.Entities;

public sealed class Repair
{
    public int Id { get; }
    public int StayId { get; }
    public int FlatId { get; }
    public int? ComplaintId { get; }
    public string Category { get; }
    public string Status { get; private set; }
    public string FlatNumber { get; }
    public string TenantName { get; }
    public string? WorkerName { get; }
    public string? WorkerPhone { get; }
    public string? ScheduledAt { get; }

    public Repair(
        int id,
        int stayId,
        int flatId,
        int? complaintId,
        string category,
        string status,
        string flatNumber = "",
        string tenantName = "",
        string? workerName = null,
        string? workerPhone = null,
        string? scheduledAt = null)
    {
        Id = id;
        StayId = stayId;
        FlatId = flatId;
        ComplaintId = complaintId;
        Category = category;
        Status = status;
        FlatNumber = flatNumber;
        TenantName = tenantName;
        WorkerName = workerName;
        WorkerPhone = workerPhone;
        ScheduledAt = scheduledAt;
    }

    public bool Assign()
    {
        if (Status != RepairStatuses.Requested) return false;
        Status = RepairStatuses.Assigned;
        return true;
    }

    public bool Schedule()
    {
        if (Status is not (RepairStatuses.Assigned or RepairStatuses.Scheduled)) return false;
        Status = RepairStatuses.Scheduled;
        return true;
    }

    public bool Start()
    {
        if (Status != RepairStatuses.Scheduled) return false;
        Status = RepairStatuses.InProgress;
        return true;
    }

    public bool Complete()
    {
        if (Status != RepairStatuses.InProgress) return false;
        Status = RepairStatuses.Completed;
        return true;
    }

    public bool Confirm()
    {
        if (Status != RepairStatuses.Completed) return false;
        Status = RepairStatuses.Confirmed;
        return true;
    }

    public bool Dispute()
    {
        if (Status != RepairStatuses.Completed) return false;
        Status = RepairStatuses.InProgress;
        return true;
    }
}
