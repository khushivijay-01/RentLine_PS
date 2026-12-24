namespace RentLine.Entities;

public sealed class Stay
{
    public int Id { get; }
    public int FlatId { get; }
    public int TenantUserId { get; }
    public string MoveIn { get; }
    public string? MoveOut { get; private set; }
    public bool IsCurrent { get; private set; }
    public string FlatNumber { get; }
    public string Floor { get; }
    public string TenantFirstName { get; }
    public string TenantLastName { get; }
    public string TenantEmail { get; }
    public decimal MonthlyRent { get; }

    public Stay(
        int id,
        int flatId,
        int tenantUserId,
        string moveIn,
        string? moveOut,
        bool isCurrent,
        string flatNumber,
        string floor,
        string tenantFirstName,
        string tenantLastName,
        string tenantEmail,
        decimal monthlyRent)
    {
        Id = id;
        FlatId = flatId;
        TenantUserId = tenantUserId;
        MoveIn = moveIn;
        MoveOut = moveOut;
        IsCurrent = isCurrent;
        FlatNumber = flatNumber;
        Floor = floor;
        TenantFirstName = tenantFirstName;
        TenantLastName = tenantLastName;
        TenantEmail = tenantEmail;
        MonthlyRent = monthlyRent;
    }

    public string TenantName => $"{TenantFirstName} {TenantLastName}".Trim();

    public void Close(string moveOutDate)
    {
        if (!IsCurrent)
        {
            throw new InvalidOperationException("A closed stay cannot be closed again.");
        }

        MoveOut = moveOutDate;
        IsCurrent = false;
    }
}
