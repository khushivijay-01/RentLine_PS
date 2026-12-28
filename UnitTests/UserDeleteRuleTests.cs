using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Services;

namespace UnitTests;

[TestClass]
public sealed class UserDeleteRuleTests
{
    [TestMethod]
    public void Check_UnverifiedAccount_ByOwner_AllowsDelete()
    {
        var owner = new User { Id = 1, RoleId = RoleIds.Owner, Verified = true };
        var target = new User { Id = 2, RoleId = RoleIds.Tenant, Verified = false };

        var result = new UserDeleteRule().Check(owner, target, 1);

        Assert.IsNull(result);
    }

    [TestMethod]
    public void Check_UnverifiedAccount_BySameAccount_AllowsDelete()
    {
        var target = new User { Id = 2, RoleId = RoleIds.Tenant, Verified = false };

        var result = new UserDeleteRule().Check(target, target, 1);

        Assert.IsNull(result);
    }

    [TestMethod]
    public void Check_NoActor_IsRefused()
    {
        var target = new User { Id = 1, RoleId = RoleIds.Owner, Verified = false };

        var result = new UserDeleteRule().Check(null, target, 0);

        Assert.AreEqual(ExitCode.Refused, result?.ExitCode);
    }

    [TestMethod]
    public void Check_LastVerifiedOwner_IsRefused()
    {
        var owner = new User { Id = 1, RoleId = RoleIds.Owner, Verified = true };

        var result = new UserDeleteRule().Check(owner, owner, 1);

        Assert.AreEqual(ExitCode.Refused, result?.ExitCode);
    }
}
