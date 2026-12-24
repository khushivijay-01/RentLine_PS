using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Services;

namespace UnitTests;

[TestClass]
public sealed class UserReadRuleTests
{
    [TestMethod]
    public void Check_TenantOwnAccount_AllowsRead()
    {
        var tenant = new User { Id = 2, RoleId = RoleIds.Tenant };

        var result = new UserReadRule().Check(tenant, tenant.Id);

        Assert.IsNull(result);
    }

    [TestMethod]
    public void Check_TenantOtherAccount_IsRefused()
    {
        var tenant = new User { Id = 2, RoleId = RoleIds.Tenant };

        var result = new UserReadRule().Check(tenant, 1);

        Assert.AreEqual(ExitCode.Refused, result?.ExitCode);
    }
}
