using RentLine.Helpers;
using RentLine.Models;

namespace UnitTests;

internal static class WorkflowFixture
{
    public static AuthFixture OccupiedFlat()
    {
        var fixture = new AuthFixture();
        fixture.SignupAndVerify(fixture.OwnerSignup());
        fixture.SignupAndVerify(fixture.TenantSignup());
        fixture.SignupAndVerify(ManagerSignup());
        fixture.SignupAndVerify(GuardSignup());
        fixture.Auth.Login("owner@example.com", "Pass1!abcdef");
        fixture.Roles.ChangeRole("manager@example.com", RoleNames.Manager);
        fixture.Roles.ChangeRole("guard@example.com", RoleNames.Guard);
        fixture.Building.CreateBuilding(new BuildingRequest
        {
            Name = "Lakeview Residency",
            TimeZone = "Asia/Kolkata",
            DueDay = 5,
            GraceDays = 3,
            FeeType = "FIXED",
            FeeAmount = 500
        });
        fixture.Building.CreateFlat(new FlatRequest { Floor = "2", Number = "B-204", MonthlyRent = 18000 });
        fixture.BuildingStaff.AssignStaff(new BuildingStaffRequest { Email = "manager@example.com" });
        fixture.BuildingStaff.AssignStaff(new BuildingStaffRequest { Email = "guard@example.com" });
        fixture.Occupancy.DirectAssign(new DirectTenantAssignmentRequest
        {
            FlatId = 1,
            TenantEmail = "asha@example.com",
            MoveInDate = "2026-04-01",
            Reason = "Owner exception for workflow tests."
        });
        return fixture;
    }

    public static SignupRequest ManagerSignup() => new()
    {
        FirstName = "Mina",
        LastName = "Patel",
        Email = "manager@example.com",
        Phone = "9987654321",
        Password = "Pass1!abcdef"
    };

    public static SignupRequest GuardSignup() => new()
    {
        FirstName = "Dev",
        LastName = "Rao",
        Email = "guard@example.com",
        Phone = "9876501234",
        Password = "Pass1!abcdef"
    };
}
