using RentLine.Entities;
using RentLine.Helpers;
using RentLine.Services;

namespace UnitTests;

[TestClass]
public sealed class InviteRuleTests
{
    [TestMethod]
    public void Check_OwnerInvitesManager_AllowsInvite()
    {
        var owner = new User { RoleId = RoleIds.Owner };

        var result = new InviteRule().Check(owner, RoleIds.Manager);

        Assert.IsNull(result);
    }

    [TestMethod]
    public void Check_ManagerInvitesOwner_IsRefused()
    {
        var manager = new User { RoleId = RoleIds.Manager };

        var result = new InviteRule().Check(manager, RoleIds.Owner);

        Assert.AreEqual(ExitCode.Refused, result?.ExitCode);
    }
}
