using Backend.Domain.Entities.Pools;
using Backend.Domain.Enums;
using NUnit.Framework;

namespace Tests.Domain.Entities.Pools;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class TagToPoolTests
{
    [Test]
    public void CreatesFromId()
    {
        var entity = new TagToPool(7, 9);
        Assert.That(entity.TagId, Is.EqualTo(7));
        Assert.That(entity.PoolId, Is.EqualTo(9));
    }

    [Test]
    public void CreatesFromNavigation()
    {
        var related = new Pool(7, "Pool", "");
        var entity = new TagToPool(7, related);
        Assert.That(entity.TagId, Is.EqualTo(7));
        Assert.That(entity.Pool, Is.SameAs(related));
        Assert.That(entity.PoolId, Is.EqualTo(related.Id));
    }

    [TestCase(0, 1, "TagId must be positive")]
    [TestCase(1, 0, "PoolId must be positive")]
    public void RejectsInvalidIds(int first, int second, string expectedMessage)
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new TagToPool(first, second))!.Message,
            Is.EqualTo(expectedMessage));
    }

}
