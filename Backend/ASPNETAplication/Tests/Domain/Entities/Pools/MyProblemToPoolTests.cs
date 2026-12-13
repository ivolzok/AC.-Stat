using Backend.Domain.Entities.Pools;
using Backend.Domain.Enums;
using NUnit.Framework;

namespace Tests.Domain.Entities.Pools;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class MyProblemToPoolTests
{
    [Test]
    public void CreatesFromId()
    {
        var entity = new MyProblemToPool(7, 9, 0);
        Assert.That(entity.MyProblemId, Is.EqualTo(7));
        Assert.That(entity.PoolId, Is.EqualTo(9));
    }

    [Test]
    public void CreatesFromNavigation()
    {
        var related = new Pool(7, "Pool", "");
        var entity = new MyProblemToPool(7, related, 0);
        Assert.That(entity.MyProblemId, Is.EqualTo(7));
        Assert.That(entity.Pool, Is.SameAs(related));
        Assert.That(entity.PoolId, Is.EqualTo(related.Id));
    }

    [TestCase(0, 1, "MyProblemId must be positive")]
    [TestCase(1, 0, "PoolId must be positive")]
    public void RejectsInvalidIds(int first, int second, string expectedMessage)
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new MyProblemToPool(first, second, 0))!.Message,
            Is.EqualTo(expectedMessage));
    }

    [Test]
    public void UpdatesPositionAndRejectsNegative()
    {
        var entity = new MyProblemToPool(7, 9, 0);
        Assert.That(entity.Position, Is.Zero);
        entity.UpdatePosition(4);
        Assert.That(entity.Position, Is.EqualTo(4));
        Assert.That(
            Assert.Throws<ArgumentException>(() => entity.UpdatePosition(-1))!.Message,
            Is.EqualTo("Position cannot be negative"));
        Assert.That(entity.Position, Is.EqualTo(4));
    }

    [Test]
    public void RejectsNegativeInitialPosition()
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new MyProblemToPool(1, 2, -1))!.Message,
            Is.EqualTo("Position cannot be negative"));
    }
}
