using RentLine.Helpers;
using RentLine.Models;

namespace UnitTests;

[TestClass]
public sealed class BuildingTests
{
    [TestMethod]
    public void Flat_CreateUpdateFilterAndDelete_StoresOwnerChanges()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");

        var building = fixture.Building.CreateBuilding(BuildingRequest());
        var added = fixture.Building.CreateFlat(new FlatRequest
        {
            Floor = "2",
            Number = "B-204",
            MonthlyRent = 18000,
            Furnishing = BuildingLimits.FlatSemiFurnished,
            Description = "Balcony and wardrobes included."
        });
        var filtered = fixture.Building.Get("204", "2026-04-01", "2026-04-01", "number");
        var updated = fixture.Building.UpdateFlat(1, new FlatRequest { Floor = "3", Number = "B-204", MonthlyRent = 19000 });
        var deleted = fixture.Building.DeleteFlat(1);
        var buildingDeleted = fixture.Building.DeleteBuilding(1);

        Assert.AreEqual(ExitCode.Success, building.ExitCode);
        Assert.AreEqual(ExitCode.Success, added.ExitCode);
        Assert.AreEqual(1, filtered.Flats.Count);
        Assert.AreEqual("B-204", filtered.Flats[0].Number);
        Assert.AreEqual(BuildingLimits.FlatSemiFurnished, filtered.Flats[0].Furnishing);
        Assert.AreEqual("Balcony and wardrobes included.", filtered.Flats[0].Description);
        Assert.AreEqual(ExitCode.Success, updated.ExitCode);
        Assert.AreEqual(ExitCode.Success, deleted.ExitCode);
        Assert.AreEqual(ExitCode.Success, buildingDeleted.ExitCode);
    }

    [TestMethod]
    public void DeleteBuilding_RemovesBuildingStaffRows()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.SignupAndVerify(new SignupRequest
        {
            FirstName = "Mina",
            LastName = "Patel",
            Email = "manager@example.com",
            Phone = "9123456780",
            Password = "Pass1!abcdef"
        });
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.Roles.ChangeRole("manager@example.com", RoleNames.Manager);
        fixture.Building.CreateBuilding(BuildingRequest());
        fixture.BuildingStaff.AssignStaff(new BuildingStaffRequest { Email = "manager@example.com" });

        var deleted = fixture.Building.DeleteBuilding(1);

        using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={Path.Combine(fixture.DirectoryPath, "rentline.db")}");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM BuildingStaff";
        var staffCount = Convert.ToInt32(command.ExecuteScalar());

        Assert.AreEqual(ExitCode.Success, deleted.ExitCode);
        Assert.AreEqual(0, staffCount);
    }

    [TestMethod]
    public void CreateFlat_WithoutBuilding_IsRefused()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");

        var result = fixture.Building.CreateFlat(new FlatRequest { Floor = "1", Number = "A-101", MonthlyRent = 10000 });

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
        Assert.AreEqual("Create the building before adding flats.", result.Message);
    }

    [TestMethod]
    public void CreateBuilding_TenantIsRefused()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.SignupAndVerify(fixture.TenantSignup());
        fixture.Auth.Login("asha@example.com", "Pass1!abcdef");

        var result = fixture.Building.CreateBuilding(BuildingRequest());

        Assert.AreEqual(ExitCode.Refused, result.ExitCode);
    }

    [TestMethod]
    public void CreateBuilding_InvalidTimeZone_IsRejected()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");

        var result = fixture.Building.CreateBuilding(new BuildingRequest
        {
            Name = "Lakeview Residency",
            TimeZone = "Mars/Olympus",
            DueDay = 5,
            GraceDays = 3,
            FeeType = "FIXED",
            FeeAmount = 500
        });

        Assert.AreEqual(ExitCode.InvalidInput, result.ExitCode);
    }

    [TestMethod]
    public void Get_CreatedFromAfterCreatedTo_ReturnsInvalidInput()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.Building.CreateBuilding(BuildingRequest());

        var result = fixture.Building.Get(null, "2026-04-02", "2026-04-01", "number");

        Assert.AreEqual(ExitCode.InvalidInput, result.ExitCode);
        Assert.AreEqual("Created from date must be on or before created to date.", result.Message);
    }

    [TestMethod]
    public void CreateFlat_DuplicateNumber_ReturnsInvalidInput()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.Building.CreateBuilding(BuildingRequest());
        fixture.Building.CreateFlat(new FlatRequest { Floor = "1", Number = "A-101", MonthlyRent = 10000 });

        var result = fixture.Building.CreateFlat(new FlatRequest { Floor = "2", Number = "A-101", MonthlyRent = 12000 });

        Assert.AreEqual(ExitCode.InvalidInput, result.ExitCode);
        Assert.AreEqual("That flat number already exists.", result.Message);
    }

    [TestMethod]
    public void CreateFlat_InvalidFurnishing_IsRejected()
    {
        using var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.Building.CreateBuilding(BuildingRequest());

        var result = fixture.Building.CreateFlat(new FlatRequest
        {
            Floor = "1",
            Number = "A-101",
            MonthlyRent = 10000,
            Furnishing = "SOMEWHAT_FURNISHED"
        });

        Assert.AreEqual(ExitCode.InvalidInput, result.ExitCode);
    }

    private static BuildingRequest BuildingRequest() => new()
    {
        Name = "Lakeview Residency",
        TimeZone = "Asia/Kolkata",
        DueDay = 5,
        GraceDays = 3,
        FeeType = "FIXED",
        FeeAmount = 500
    };
}
