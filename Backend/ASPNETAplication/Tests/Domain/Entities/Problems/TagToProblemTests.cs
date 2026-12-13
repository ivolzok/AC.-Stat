using Backend.Domain.Entities.Problems;
using Backend.Domain.Enums;
using NUnit.Framework;

namespace Tests.Domain.Entities.Problems;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class TagToProblemTests
{
    [Test]
    public void CreatesFromId()
    {
        var entity = new TagToProblem(7, 9);
        Assert.That(entity.TagId, Is.EqualTo(7));
        Assert.That(entity.ProblemId, Is.EqualTo(9));
    }

    [Test]
    public void CreatesFromNavigation()
    {
        var related = new Problem(7, PlatformType.Timus, "P", "link", "statement", 0);
        var entity = new TagToProblem(7, related);
        Assert.That(entity.TagId, Is.EqualTo(7));
        Assert.That(entity.Problem, Is.SameAs(related));
        Assert.That(entity.ProblemId, Is.EqualTo(related.Id));
    }

    [TestCase(0, 1, "TagId must be positive")]
    [TestCase(1, 0, "ProblemId must be positive")]
    public void RejectsInvalidIds(int first, int second, string expectedMessage)
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new TagToProblem(first, second))!.Message,
            Is.EqualTo(expectedMessage));
    }

}
