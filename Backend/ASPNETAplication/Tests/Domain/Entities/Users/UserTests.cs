using Backend.Domain.Entities.Users;
using Backend.Domain.Enums;
using NUnit.Framework;

namespace Tests.Domain.Entities.Users;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class UserTests
{
    [Test]
    public void UpdatesProfileAndActivity()
    {
        var user = new User("email", "hash");
        Assert.That(user.Email, Is.EqualTo("email"));
        Assert.That(user.PasswordHash, Is.EqualTo("hash"));
        Assert.That(user.Status, Is.EqualTo(UserStatusType.Student));
        Assert.That(user.Name, Is.Empty);
        Assert.That(user.Organization, Is.Empty);
        user.ChangeName(" " + new string('n', 150) + " ");
        user.ChangeOrganization(" " + new string('o', 150) + " ");
        user.ChangeStatus(UserStatusType.Teacher);
        var next = user.LastActivityDate.AddSeconds(1);
        user.UpdateActivityDate(next);
        Assert.That(user.Name, Is.EqualTo(new string('n', 150)));
        Assert.That(user.Organization, Is.EqualTo(new string('o', 150)));
        Assert.That(user.Status, Is.EqualTo(UserStatusType.Teacher));
        Assert.That(user.LastActivityDate, Is.EqualTo(next));
        Assert.That(
            Assert.Throws<ArgumentException>(() => user.UpdateActivityDate(next.AddTicks(-1)))!.Message,
            Is.EqualTo("New activity date cannot be in the past"));
        user.UpdateActivityDate(next);
    }

    [TestCase(null, "hash", "Email cannot be null or empty")]
    [TestCase("email", null, "PasswordHash cannot be null or empty")]
    public void RejectsInvalidCredentials(string? email, string? hash, string expectedMessage)
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new User(email!, hash!))!.Message,
            Is.EqualTo(expectedMessage));
    }

    [Test]
    public void RejectsInvalidProfile()
    {
        var user = new User("email", "hash");
        Assert.That(
            Assert.Throws<ArgumentException>(() => user.ChangeName(null!))!.Message,
            Is.EqualTo("Name cannot be null or empty"));
        Assert.That(
            Assert.Throws<ArgumentException>(() => user.ChangeName(" "))!.Message,
            Is.EqualTo("Name cannot be null or empty"));
        Assert.That(
            Assert.Throws<ArgumentException>(() => user.ChangeName(new string('x', 151)))!.Message,
            Is.EqualTo("Name cannot be longer than 150 characters"));
        Assert.That(
            Assert.Throws<ArgumentException>(() => user.ChangeOrganization(null!))!.Message,
            Is.EqualTo("Organization cannot be null"));
        Assert.That(
            Assert.Throws<ArgumentException>(() => user.ChangeOrganization(new string('x', 151)))!.Message,
            Is.EqualTo("Organization cannot be longer than 150 characters"));
        Assert.That(
            Assert.Throws<ArgumentException>(() => user.ChangeStatus((UserStatusType)2))!.Message,
            Is.EqualTo("Unrecognized user status"));
        user.ChangeOrganization(" ");
        Assert.That(user.Organization, Is.Empty);
    }
}
