using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Services;

namespace UnitTests;

[TestClass]
public sealed class OccupancyRuleTests
{
    [TestMethod]
    public void OccupancyViewRule_KnownRole_AllowsView()
    {
        var result = new OccupancyViewRule().Check(UserWithRole(RoleIds.Guard));

        Assert.IsNull(result);
    }

    [TestMethod]
    public void OccupancyViewRule_MissingLogin_RefusesView()
    {
        var result = new OccupancyViewRule().Check(null);

        Assert.AreEqual(ExitCode.Refused, result!.ExitCode);
    }

    [TestMethod]
    public void OccupancyApplyRule_Tenant_AllowsApplication()
    {
        var result = new OccupancyApplyRule().Check(UserWithRole(RoleIds.Tenant));

        Assert.IsNull(result);
    }

    [TestMethod]
    public void OccupancyApplyRule_Guard_RefusesApplication()
    {
        var result = new OccupancyApplyRule().Check(UserWithRole(RoleIds.Guard));

        Assert.AreEqual(ExitCode.Refused, result!.ExitCode);
    }

    private static User UserWithRole(int roleId) => new()
    {
        Id = 1,
        Email = "user@example.com",
        RoleId = roleId,
        Verified = true
    };
}
