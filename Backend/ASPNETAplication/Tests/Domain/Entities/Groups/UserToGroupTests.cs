using Backend.Domain.Entities.Groups;
using Backend.Domain.Enums;
using NUnit.Framework;

namespace Tests.Domain.Entities.Groups;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class UserToGroupTests
{
    [Test]
    public void ChangesStudentRoleOnce()
    {
        var group = new Group("Group", "");
        var member = new UserToGroup(7, group, GroupRoleType.Student);
        Assert.That(member.Group, Is.SameAs(group));
        Assert.That(member.GroupId, Is.EqualTo(group.Id));
        Assert.That(member.UserId, Is.EqualTo(7));
        var updated = member.UpdatedAt;
        member.ChangeRole(GroupRoleType.Student);
        Assert.That(member.UpdatedAt, Is.EqualTo(updated));
        member.ChangeRole(GroupRoleType.Manager);
        Assert.That(member.Role, Is.EqualTo(GroupRoleType.Manager));
        Assert.That(
            Assert.Throws<InvalidOperationException>(() => member.ChangeRole(GroupRoleType.Student))!.Message,
            Is.EqualTo("Cannot change manager role"));
    }

    [Test]
    public void CreatesByIdAndRejectsUnknownRole()
    {
        var member = new UserToGroup(7, 9, GroupRoleType.Student);
        Assert.That(member.GroupId, Is.EqualTo(9));
        Assert.That(
            Assert.Throws<ArgumentException>(() => member.ChangeRole((GroupRoleType)2))!.Message,
            Is.EqualTo("Invalid group role"));
        Assert.That(member.Role, Is.EqualTo(GroupRoleType.Student));
    }

    [TestCase(0, 1, 0, "UserId must be positive")]
    [TestCase(1, 0, 0, "GroupId must be positive")]
    [TestCase(1, 1, 2, "Invalid group role")]
    public void RejectsInvalidIdsOrRole(int user, int group, int role, string expectedMessage)
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new UserToGroup(user, group, (GroupRoleType)role))!.Message,
            Is.EqualTo(expectedMessage));
    }

    [Test]
    public void RejectsNullGroup()
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new UserToGroup(1, null!, GroupRoleType.Student))!.Message,
            Is.EqualTo("Group cannot be null"));
    }

    [TestCase(1, 2, "Invalid group role")]
    public void RejectsInvalidNavigationArguments(int user, int role, string expectedMessage)
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new UserToGroup(
                user,
                new Group("G", ""),
                (GroupRoleType)role))!.Message,
            Is.EqualTo(expectedMessage));
    }
}
