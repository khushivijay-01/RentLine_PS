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
            Occupation = valid.Occupation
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

    private static OccupancyApplicationRequest ValidApplication() => new()
    {
        FlatId = 1,
        DateOfBirth = "1992-05-04",
        Address = "12 Lake Road, Pune",
        EmergencyContactName = "Ravi Menon",
        EmergencyContactPhone = "9123456789",
        Occupants = [new OtherOccupantRequest { Name = "Kiran Menon", Relationship = "Sibling", Age = 24 }],
        Occupation = "Designer"
    };
}
