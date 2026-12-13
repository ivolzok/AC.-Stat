using Backend.Domain.Entities.Groups;
using Backend.Domain.Enums;
using NUnit.Framework;

namespace Tests.Domain.Entities.Groups;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class GroupTests
{
    [Test]
    public void CreatesAndUpdatesNormalizedDetails()
    {
        var before = DateTime.UtcNow;
        var entity = new Group(" Name ", " Description ");
        Assert.That(entity.Name, Is.EqualTo("Name"));
        Assert.That(entity.Description, Is.EqualTo("Description"));
        Assert.That(entity.CreatedAt, Is.InRange(before, DateTime.UtcNow));
        Assert.That(entity.UpdatedAt, Is.InRange(entity.CreatedAt, DateTime.UtcNow));
        var created = entity.CreatedAt;
        entity.UpdateDetails(new string('n', 100), new string('d', 1000));
        Assert.That(entity.Name, Is.EqualTo(new string('n', 100)));
        Assert.That(entity.Description, Is.EqualTo(new string('d', 1000)));
        Assert.That(entity.CreatedAt, Is.EqualTo(created));
        Assert.That(entity.UpdatedAt, Is.InRange(created, DateTime.UtcNow));
    }

    [TestCase(null)]
    [TestCase(" ")]
    public void RejectsBlankName(string? name)
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new Group(name!, ""))!.Message,
            Is.EqualTo("Group name cannot be empty"));
    }

    [Test]
    public void RejectsLongName()
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new Group(new string('x', 101), ""))!.Message,
            Is.EqualTo("Group name is too long"));
    }

    [Test]
    public void RejectsNullDescription()
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new Group("Name", null!))!.Message,
            Is.EqualTo("Group description cannot be null"));
    }

    [Test]
    public void RejectsLongDescription()
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new Group("Name", new string('x', 1001)))!.Message,
            Is.EqualTo("Group description is too long"));
    }

}
