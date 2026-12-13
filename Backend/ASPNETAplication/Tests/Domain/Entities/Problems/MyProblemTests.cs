using Backend.Domain.Entities.Problems;
using Backend.Domain.Enums;
using NUnit.Framework;

namespace Tests.Domain.Entities.Problems;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class MyProblemTests
{
    [TestCase(0)]
    [TestCase(1000)]
    public void CreatesAndUpdatesRate(int rate)
    {
        var entity = new MyProblem(7, 9, rate);
        Assert.That(entity.UserId, Is.EqualTo(7));
        Assert.That(entity.ProblemId, Is.EqualTo(9));
        Assert.That(entity.Rate, Is.EqualTo(rate));
        entity.UpdateRate(1000 - rate);
        Assert.That(entity.Rate, Is.EqualTo(1000 - rate));
        Assert.That(
            Assert.Throws<ArgumentException>(() => entity.UpdateRate(-1))!.Message,
            Is.EqualTo("Rate must be between 0 and 1000"));
        Assert.That(
            Assert.Throws<ArgumentException>(() => entity.UpdateRate(1001))!.Message,
            Is.EqualTo("Rate must be between 0 and 1000"));
    }

    [Test]
    public void CreatesFromProblem()
    {
        var problem = new Problem(7, PlatformType.Timus, "P", "link", "statement", 0);
        var entity = new MyProblem(9, problem, 42);
        Assert.That(entity.Problem, Is.SameAs(problem));
        Assert.That(entity.ProblemId, Is.EqualTo(problem.Id));
        Assert.That(entity.UserId, Is.EqualTo(9));
        Assert.That(entity.Rate, Is.EqualTo(42));
    }

    [TestCase(0, 1, 0, "UserId must be positive")]
    [TestCase(1, 0, 0, "ProblemId must be positive")]
    [TestCase(1, 1, -1, "Rate must be between 0 and 1000")]
    [TestCase(1, 1, 1001, "Rate must be between 0 and 1000")]
    public void RejectsInvalidFields(int user, int problem, int rate, string expectedMessage)
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new MyProblem(user, problem, rate))!.Message,
            Is.EqualTo(expectedMessage));
    }

    [Test]
    public void RejectsNullProblem()
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new MyProblem(1, null!, 0))!.Message,
            Is.EqualTo("Problem cannot be null"));
    }

}
