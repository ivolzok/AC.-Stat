using Backend.Domain.Entities.Contests;
using Backend.Domain.Enums;
using NUnit.Framework;

namespace Tests.Domain.Entities.Contests;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class ContestProblemTests
{
    [TestCase(0, 1)]
    [TestCase(1000, 100)]
    public void SnapshotsTagsAndFields(int rate, int points)
    {
        var start = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var contest = new Contest(7, "Contest", "", start, start.AddHours(1));
        var tags = new[] { "dp", "graphs" };
        var item = new ContestProblem(contest, 9, 0, rate, points, tags);
        tags[0] = "changed";
        item.Tags[1] = "changed";
        Assert.That(item.Tags, Is.EqualTo(new[] { "dp", "graphs" }));
        Assert.That(item.Contest, Is.SameAs(contest));
        Assert.That(item.ContestId, Is.EqualTo(contest.Id));
        Assert.That(item.ProblemId, Is.EqualTo(9));
        Assert.That(item.Position, Is.Zero);
        Assert.That(item.Rate, Is.EqualTo(rate));
        Assert.That(item.Points, Is.EqualTo(points));
    }

    [TestCase(0, 0, 0, 1, "ProblemId must be positive")]
    [TestCase(1, -1, 0, 1, "Position cannot be negative")]
    [TestCase(1, 0, -1, 1, "Rate must be between 0 and 1000")]
    [TestCase(1, 0, 1001, 1, "Rate must be between 0 and 1000")]
    [TestCase(1, 0, 0, 0, "Points must be between 1 and 100")]
    [TestCase(1, 0, 0, 101, "Points must be between 1 and 100")]
    public void RejectsInvalidFields(int problem, int position, int rate, int points, string expectedMessage)
    {
        var start = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var contest = new Contest(7, "Contest", "", start, start.AddHours(1));
        Assert.That(
            Assert.Throws<ArgumentException>(
                () => new ContestProblem(contest, problem, position, rate, points, Array.Empty<string>()))!.Message,
            Is.EqualTo(expectedMessage));
    }

    [Test]
    public void RejectsNullContest()
    {
        Assert.That(
            Assert.Throws<ArgumentException>(
                () => new ContestProblem(null!, 1, 0, 0, 1, Array.Empty<string>()))!.Message,
            Is.EqualTo("Contest cannot be null"));
    }

    [TestCase(true, "Tags cannot be null")]
    [TestCase(false, "Tag name cannot be empty")]
    public void RejectsInvalidTags(bool missing, string expectedMessage)
    {
        var start = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var contest = new Contest(7, "Contest", "", start, start.AddHours(1));
        Assert.That(
            Assert.Throws<ArgumentException>(
                () => new ContestProblem(contest, 1, 0, 0, 1, missing ? null! : new[] { "dp", " " }))!.Message,
            Is.EqualTo(expectedMessage));
    }
}
