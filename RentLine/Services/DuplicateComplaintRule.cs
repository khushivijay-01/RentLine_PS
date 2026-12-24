using RentLine.Entities;

namespace RentLine.Services;

public sealed class DuplicateComplaintRule
{
    public Complaint? FindMatch(Complaint? existing) => existing;
}
