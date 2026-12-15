using Backend.Domain.Entities.Groups;
using Backend.Domain.Enums;
using NUnit.Framework;

namespace Tests.Domain.Entities.Groups;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class InvitationTests
{
    [Test]
    public void ConsumesExactlyMaxUses()
    {
        var invitation = new Invitation(7, "token", GroupRoleType.Student, 2);
        Assert.That(invitation.GroupId, Is.EqualTo(7));
        Assert.That(invitation.Token, Is.EqualTo("token"));
        Assert.That(invitation.Role, Is.EqualTo(GroupRoleType.Student));
        Assert.That(invitation.MaxUses, Is.EqualTo(2));
        Assert.That(invitation.UsesCount, Is.Zero);
        Assert.That(invitation.IsActive(), Is.True);
        invitation.IncrementUses();
        Assert.That(invitation.UsesCount, Is.EqualTo(1));
        Assert.That(invitation.IsActive(), Is.True);
        invitation.IncrementUses();
        Assert.That(invitation.UsesCount, Is.EqualTo(2));
        Assert.That(invitation.IsActive(), Is.False);
        Assert.That(
            Assert.Throws<InvalidOperationException>(() => invitation.IncrementUses())!.Message,
            Is.EqualTo("Invitation usage limit has been reached"));
        Assert.That(invitation.UsesCount, Is.EqualTo(2));
    }

    [TestCase(0, "token", 0, 1, "GroupId must be positive")]
    [TestCase(1, null, 0, 1, "Token cannot be empty")]
    [TestCase(1, "token", 2, 1, "Invalid group role")]
    [TestCase(1, "token", 0, 0, "MaxUses must be positive")]
    public void RejectsInvalidArguments(int group, string? token, int role, int maxUses, string expectedMessage)
    {
        Assert.That(
            Assert.Throws<ArgumentException>(
                () => new Invitation(group, token!, (GroupRoleType)role, maxUses))!.Message,
            Is.EqualTo(expectedMessage));
    }
}
