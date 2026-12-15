using Backend.Domain.Entities.Pools;
using Backend.Domain.Enums;
using NUnit.Framework;

namespace Tests.Domain.Entities.Pools;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class PoolTests
{
    [Test]
    public void CreatesAndUpdatesNormalizedDetails()
    {
        var before = DateTime.UtcNow;
        var entity = new Pool(7, " Name ", " Description ");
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
        Assert.That(entity.UserId, Is.EqualTo(7));
    }

    [TestCase(null)]
    [TestCase(" ")]
    public void RejectsBlankName(string? name)
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new Pool(7, name!, ""))!.Message,
            Is.EqualTo("Pool name cannot be empty"));
    }

    [Test]
    public void RejectsLongName()
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new Pool(7, new string('x', 101), ""))!.Message,
            Is.EqualTo("Pool name is too long"));
    }

    [Test]
    public void RejectsNullDescription()
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new Pool(7, "Name", null!))!.Message,
            Is.EqualTo("Pool description cannot be null"));
    }

    [Test]
    public void RejectsLongDescription()
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new Pool(7, "Name", new string('x', 1001)))!.Message,
            Is.EqualTo("Pool description is too long"));
    }

    [TestCase(0)]
    public void RejectsInvalidOwner(int id)
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new Pool(id, "Name", ""))!.Message,
            Is.EqualTo("UserId must be positive"));
    }

}
