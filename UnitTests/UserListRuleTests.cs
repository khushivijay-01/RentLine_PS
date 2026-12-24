using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Services;

namespace UnitTests;

[TestClass]
public sealed class UserListRuleTests
{
    [TestMethod]
    public void Check_Owner_AllowsList()
    {
        var result = new UserListRule().Check(new User { RoleId = RoleIds.Owner });

        Assert.IsNull(result);
    }

    [TestMethod]
    public void Check_Tenant_IsRefused()
    {
        var result = new UserListRule().Check(new User { RoleId = RoleIds.Tenant });

        Assert.AreEqual(ExitCode.Refused, result?.ExitCode);
    }
}
