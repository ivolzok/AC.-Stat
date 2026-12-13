using Backend.Domain.Entities.Contests;
using Backend.Domain.Enums;
using NUnit.Framework;

namespace Tests.Domain.Entities.Contests;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class ContestTests
{
    private static readonly DateTime Start = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    [Test]
    public void CreatesAndUpdatesNormalizedDetails()
    {
        var before = DateTime.UtcNow;
        var entity = new Contest(7, " Name ", " Description ", Start, Start.AddHours(1));
        Assert.That(entity.Name, Is.EqualTo("Name"));
        Assert.That(entity.Description, Is.EqualTo("Description"));
        Assert.That(entity.CreatedAt, Is.InRange(before, DateTime.UtcNow));
        Assert.That(entity.UpdatedAt, Is.InRange(entity.CreatedAt, DateTime.UtcNow));
        var created = entity.CreatedAt;
        entity.UpdateDetails(new string('n', 100), new string('d', 1000), Start.AddHours(2), Start.AddHours(3));
        Assert.That(entity.Name, Is.EqualTo(new string('n', 100)));
        Assert.That(entity.Description, Is.EqualTo(new string('d', 1000)));
        Assert.That(entity.CreatedAt, Is.EqualTo(created));
        Assert.That(entity.UpdatedAt, Is.InRange(created, DateTime.UtcNow));
        Assert.That(entity.GroupId, Is.EqualTo(7));
        Assert.That(entity.StartsAt, Is.EqualTo(Start.AddHours(2)));
        Assert.That(entity.EndsAt, Is.EqualTo(Start.AddHours(3)));
    }

    [TestCase(null)]
    [TestCase(" ")]
    public void RejectsBlankName(string? name)
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new Contest(7, name!, "", Start, Start.AddHours(1)))!.Message,
            Is.EqualTo("Contest name cannot be empty"));
    }

    [Test]
    public void RejectsLongName()
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new Contest(
                7,
                new string('x', 101),
                "",
                Start,
                Start.AddHours(1)))!.Message,
            Is.EqualTo("Contest name is too long"));
    }

    [Test]
    public void RejectsNullDescription()
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new Contest(7, "Name", null!, Start, Start.AddHours(1)))!.Message,
            Is.EqualTo("Contest description cannot be null"));
    }

    [Test]
    public void RejectsLongDescription()
    {
        Assert.That(
            Assert.Throws<ArgumentException>(
                () => new Contest(7, "Name", new string('x', 1001), Start, Start.AddHours(1)))!.Message,
            Is.EqualTo("Contest description is too long"));
    }

    [TestCase(0)]
    public void RejectsInvalidOwner(int id)
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new Contest(id, "Name", "", Start, Start.AddHours(1)))!.Message,
            Is.EqualTo("GroupId must be positive"));
    }

    [TestCase(DateTimeKind.Local, DateTimeKind.Utc)]
    [TestCase(DateTimeKind.Utc, DateTimeKind.Unspecified)]
    public void RejectsInvalidDates(DateTimeKind startKind, DateTimeKind endKind)
    {
        Assert.That(
            Assert.Throws<ArgumentException>(
                () => new Contest(
                    7,
                    "Name",
                    "",
                    DateTime.SpecifyKind(Start, startKind),
                    DateTime.SpecifyKind(Start.AddHours(1), endKind)))!.Message,
            Is.EqualTo("Contest dates must be in UTC"));
    }

    [TestCase(0)]
    public void RejectsNonIncreasingDates(int seconds)
    {
        Assert.That(
            Assert.Throws<ArgumentException>(
                () => new Contest(7, "Name", "", Start, Start.AddSeconds(seconds)))!.Message,
            Is.EqualTo("End date must be later than start date"));
    }

}
