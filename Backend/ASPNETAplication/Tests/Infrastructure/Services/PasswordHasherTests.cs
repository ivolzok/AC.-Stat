using Backend.Infrastructure.Services;
using NUnit.Framework;

namespace Tests.Infrastructure.Services;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class PasswordHasherTests
{
    [Test]
    public void HashesWithSaltAndVerifies()
    {
        var service = new PasswordHasher();
        var first = service.Hash("password123!");
        var second = service.Hash("password123!");
        Assert.That(first, Is.Not.EqualTo(second));
        Assert.That(first, Is.Not.EqualTo("password123!"));
        Assert.That(service.Verify("password123!", first), Is.True);
        Assert.That(service.Verify("password123!", second), Is.True);
        Assert.That(service.Verify("wrong", first), Is.False);
    }

    [TestCase("invalid!")]
    [TestCase("AA==")]
    public void RejectsMalformedHash(string hash)
    {
        Assert.That(new PasswordHasher().Verify("password", hash), Is.False);
    }
}
