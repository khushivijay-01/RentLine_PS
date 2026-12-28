using RentLine.Helpers;
using RentLine.Models;
using RentLine.Services;

namespace UnitTests;

[TestClass]
public sealed class OccupancyValidatorTests
{
    private readonly OccupancyValidator _validator = new();
    private readonly DateTime _today = new(2026, 4, 10, 0, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public void ValidateApplication_CompleteRequest_ReturnsNull()
    {
        var result = _validator.ValidateApplication(ValidApplication(), _today);

        Assert.IsNull(result);
    }

    [TestMethod]
    public void ValidateApplication_NotDecidedDates_ReturnsNull()
    {
        var valid = ValidApplication();
        var request = new OccupancyApplicationRequest
        {
            FlatId = valid.FlatId,
            DateOfBirth = valid.DateOfBirth,
            Address = valid.Address,
            EmergencyContactName = valid.EmergencyContactName,
            EmergencyContactPhone = valid.EmergencyContactPhone,
            Occupants = valid.Occupants,
            Occupation = valid.Occupation,
            NeededUntil = OccupancyLimits.NotDecided,
            RequestedMoveIn = OccupancyLimits.NotDecided
        };

        var result = _validator.ValidateApplication(request, _today);

        Assert.IsNull(result);
    }

    [TestMethod]
    public void ValidateApplication_NotDecidedDatesIgnoreCase_ReturnsNull()
    {
        var valid = ValidApplication();
        var request = new OccupancyApplicationRequest
        {
            FlatId = valid.FlatId,
            DateOfBirth = valid.DateOfBirth,
            Address = valid.Address,
            EmergencyContactName = valid.EmergencyContactName,
            EmergencyContactPhone = valid.EmergencyContactPhone,
            Occupants = valid.Occupants,
            Occupation = valid.Occupation,
            NeededUntil = "not_decided",
            RequestedMoveIn = "not_decided"
        };

        var result = _validator.ValidateApplication(request, _today);

        Assert.IsNull(result);
    }

    [TestMethod]
    public void ValidateApplication_NeededUntilBeforeMoveIn_ReturnsInvalidInput()
    {
        var valid = ValidApplication();
        var request = new OccupancyApplicationRequest
        {
            FlatId = valid.FlatId,
            DateOfBirth = valid.DateOfBirth,
            Address = valid.Address,
            EmergencyContactName = valid.EmergencyContactName,
            EmergencyContactPhone = valid.EmergencyContactPhone,
            Occupants = valid.Occupants,
            Occupation = valid.Occupation,
            NeededUntil = "2026-04-10",
            RequestedMoveIn = "2026-04-12"
        };

        var result = _validator.ValidateApplication(request, _today);

        Assert.AreEqual(ExitCode.InvalidInput, result!.ExitCode);
    }

    [TestMethod]
    public void ValidateApplication_NeededUntilInThePast_ReturnsInvalidInput()
    {
        var valid = ValidApplication();
        var request = new OccupancyApplicationRequest
        {
            FlatId = valid.FlatId,
            DateOfBirth = valid.DateOfBirth,
            Address = valid.Address,
            EmergencyContactName = valid.EmergencyContactName,
            EmergencyContactPhone = valid.EmergencyContactPhone,
            Occupants = valid.Occupants,
            Occupation = valid.Occupation,
            NeededUntil = "2026-04-09",
            RequestedMoveIn = valid.RequestedMoveIn
        };

        var result = _validator.ValidateApplication(request, _today);

        Assert.AreEqual(ExitCode.InvalidInput, result!.ExitCode);
    }

    [TestMethod]
    public void ValidateApplication_PhoneWithoutTenDigits_ReturnsInvalidInput()
    {
        var valid = ValidApplication();
        var request = new OccupancyApplicationRequest
        {
            FlatId = valid.FlatId,
            DateOfBirth = valid.DateOfBirth,
            Address = valid.Address,
            EmergencyContactName = valid.EmergencyContactName,
            EmergencyContactPhone = "91234",
            Occupants = valid.Occupants,
            Occupation = valid.Occupation,
            NeededUntil = valid.NeededUntil,
            RequestedMoveIn = valid.RequestedMoveIn
        };

        var result = _validator.ValidateApplication(request, _today);

        Assert.AreEqual(ExitCode.InvalidInput, result!.ExitCode);
    }

    [TestMethod]
    public void ValidateIdentityNote_OfflineCheckNote_ReturnsNull()
    {
        var result = _validator.ValidateIdentityNote("Checked the applicant's offline identity document in person.");

        Assert.IsNull(result);
    }

    [TestMethod]
    public void ValidateIdentityNote_ContainsAadhaarNumber_ReturnsInvalidInput()
    {
        var result = _validator.ValidateIdentityNote("Aadhaar 1234 5678 9012 checked.");

        Assert.AreEqual(ExitCode.InvalidInput, result!.ExitCode);
    }

    [TestMethod]
    public void ValidateMoveInDate_Today_ReturnsNull()
    {
        var result = _validator.ValidateMoveInDate("2026-04-10", _today);

        Assert.IsNull(result);
    }

    [TestMethod]
    public void ValidateMoveInDate_FutureDate_ReturnsInvalidInput()
    {
        var result = _validator.ValidateMoveInDate("2026-04-11", _today);

        Assert.AreEqual(ExitCode.InvalidInput, result!.ExitCode);
    }

    [TestMethod]
    public void ValidateMoveOutDate_FutureDate_ReturnsNull()
    {
        var result = _validator.ValidateMoveOutDate("2026-04-20", "2026-04-01");

        Assert.IsNull(result);
    }

    [TestMethod]
    public void ValidateMoveOutDate_BeforeMoveIn_ReturnsInvalidInput()
    {
        var result = _validator.ValidateMoveOutDate("2026-03-31", "2026-04-01");

        Assert.AreEqual(ExitCode.InvalidInput, result!.ExitCode);
    }

    [TestMethod]
    public void RefuseFutureMoveOutApproval_FutureDate_ReturnsRefused()
    {
        var result = _validator.RefuseFutureMoveOutApproval("2026-04-11", _today);

        Assert.AreEqual(ExitCode.Refused, result!.ExitCode);
    }

    [TestMethod]
    public void RefuseFutureMoveOutApproval_Today_ReturnsNull()
    {
        var result = _validator.RefuseFutureMoveOutApproval("2026-04-10", _today);

        Assert.IsNull(result);
    }

    private static OccupancyApplicationRequest ValidApplication() => new()
    {
        FlatId = 1,
        DateOfBirth = "1992-05-04",
        Address = "12 Lake Road, Pune",
        EmergencyContactName = "Ravi Menon",
        EmergencyContactPhone = "9123456789",
        Occupants = [new OtherOccupantRequest { Name = "Kiran Menon", Relationship = "Sibling", Age = 24 }],
        Occupation = "Designer",
        NeededUntil = "2026-12-31",
        RequestedMoveIn = "2026-04-10"
    };
}
