using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Services;

namespace UnitTests;

[TestClass]
public sealed class UserDeleteRuleTests
{
    [TestMethod]
    public void Check_UnverifiedAccount_AllowsDelete()
    {
        var target = new User { Id = 1, RoleId = RoleIds.Owner, Verified = false };

        var result = new UserDeleteRule().Check(null, target, 0);

        Assert.IsNull(result);
    }

    [TestMethod]
    public void Check_LastVerifiedOwner_IsRefused()
    {
        var owner = new User { Id = 1, RoleId = RoleIds.Owner, Verified = true };

        var result = new UserDeleteRule().Check(owner, owner, 1);

        Assert.AreEqual(ExitCode.Refused, result?.ExitCode);
    }
}
