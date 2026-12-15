using Backend.Domain.Entities.Tags;
using Backend.Domain.Enums;
using NUnit.Framework;

namespace Tests.Domain.Entities.Tags;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class TagTests
{
    [Test]
    public void TrimsAndAcceptsMaximumLength()
    {
        var tag = new Tag(" " + new string('x', 100) + " ");
        Assert.That(tag.Name, Is.EqualTo(new string('x', 100)));
    }

    [TestCase(null)]
    [TestCase(" ")]
    public void RejectsBlankName(string? name)
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new Tag(name!))!.Message,
            Is.EqualTo("Tag name cannot be empty"));
    }

    [Test]
    public void RejectsLongName()
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new Tag(new string('x', 101)))!.Message,
            Is.EqualTo("Tag name is too long"));
    }
}
