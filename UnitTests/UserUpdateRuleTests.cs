using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Services;

namespace UnitTests;

[TestClass]
public sealed class UserUpdateRuleTests
{
    [TestMethod]
    public void Check_OwnProfile_AllowsUpdate()
    {
        var owner = new User { Id = 1, RoleId = RoleIds.Owner };

        var result = new UserUpdateRule().Check(owner, owner.Id);

        Assert.IsNull(result);
    }

    [TestMethod]
    public void Check_OtherProfile_IsRefused()
    {
        var owner = new User { Id = 1, RoleId = RoleIds.Owner };

        var result = new UserUpdateRule().Check(owner, 2);

        Assert.AreEqual(ExitCode.Refused, result?.ExitCode);
    }
}
