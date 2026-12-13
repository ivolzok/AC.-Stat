using Backend.Domain.Entities.Problems;
using Backend.Domain.Enums;
using NUnit.Framework;

namespace Tests.Domain.Entities.Problems;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class ProblemTests
{
    [TestCase(0)]
    [TestCase(1000)]
    public void CreatesNormalizedProblem(int rate)
    {
        var entity = new Problem(7, PlatformType.Acmp, " Name ", " link ", " statement ", rate);
        Assert.That(entity.PlatformProblemId, Is.EqualTo(7));
        Assert.That(entity.Platform, Is.EqualTo(PlatformType.Acmp));
        Assert.That(entity.Name, Is.EqualTo("Name"));
        Assert.That(entity.Link, Is.EqualTo("link"));
        Assert.That(entity.Statement, Is.EqualTo(" statement "));
        Assert.That(entity.Rate, Is.EqualTo(rate));
        Assert.That(entity.CreatedAt.Kind, Is.EqualTo(DateTimeKind.Utc));
    }

    [TestCase(0, 0, "N", "L", "S", 0, "PlatformProblemId must be positive")]
    [TestCase(1, 2, "N", "L", "S", 0, "Invalid platform")]
    [TestCase(1, 0, null, "L", "S", 0, "Problem name cannot be empty")]
    [TestCase(1, 0, "N", null, "S", 0, "Problem link cannot be empty")]
    [TestCase(1, 0, "N", "L", null, 0, "Problem statement cannot be empty")]
    [TestCase(1, 0, "N", "L", "S", -1, "Rate must be between 0 and 1000")]
    [TestCase(1, 0, "N", "L", "S", 1001, "Rate must be between 0 and 1000")]
    public void RejectsInvalidFields(
        int id,
        int platform,
        string? name,
        string? link,
        string? statement,
        int rate,
        string expectedMessage)
    {
        Assert.That(
            Assert.Throws<ArgumentException>(
                () => new Problem(id, (PlatformType)platform, name!, link!, statement!, rate))!.Message,
            Is.EqualTo(expectedMessage));
    }

    [Test]
    public void ChecksLengthBoundaries()
    {
        var entity = new Problem(1, PlatformType.Timus, new string('n', 500), new string('l', 2048), "S", 0);
        Assert.That(entity.Name.Length, Is.EqualTo(500));
        Assert.That(entity.Link.Length, Is.EqualTo(2048));
        Assert.That(
            Assert.Throws<ArgumentException>(
                () => new Problem(1, PlatformType.Timus, new string('n', 501), "L", "S", 0))!.Message,
            Is.EqualTo("Problem name is too long"));
        Assert.That(
            Assert.Throws<ArgumentException>(
                () => new Problem(1, PlatformType.Timus, "N", new string('l', 2049), "S", 0))!.Message,
            Is.EqualTo("Problem link is too long"));
    }
}
