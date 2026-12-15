using Backend.Domain.Entities.Problems;
using Backend.Domain.Enums;
using NUnit.Framework;

namespace Tests.Domain.Entities.Problems;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class TagToMyProblemTests
{
    [Test]
    public void CreatesFromId()
    {
        var entity = new TagToMyProblem(7, 9);
        Assert.That(entity.TagId, Is.EqualTo(7));
        Assert.That(entity.MyProblemId, Is.EqualTo(9));
    }

    [Test]
    public void CreatesFromNavigation()
    {
        var related = new MyProblem(7, 8, 0);
        var entity = new TagToMyProblem(7, related);
        Assert.That(entity.TagId, Is.EqualTo(7));
        Assert.That(entity.MyProblem, Is.SameAs(related));
        Assert.That(entity.MyProblemId, Is.EqualTo(related.Id));
    }

    [TestCase(0, 1, "TagId must be positive")]
    [TestCase(1, 0, "MyProblemId must be positive")]
    public void RejectsInvalidIds(int first, int second, string expectedMessage)
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new TagToMyProblem(first, second))!.Message,
            Is.EqualTo(expectedMessage));
    }

}
