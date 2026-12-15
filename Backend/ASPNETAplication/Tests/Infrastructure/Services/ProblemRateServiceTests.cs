using Backend.Infrastructure.Services;
using Backend.Domain.Enums;
using NUnit.Framework;

namespace Tests.Infrastructure.Services;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class ProblemRateServiceTests
{
    [TestCase(PlatformType.Timus, -1, 0)]
    [TestCase(PlatformType.Timus, 0, 1)]
    [TestCase(PlatformType.Timus, 14, 1)]
    [TestCase(PlatformType.Timus, 20, 4)]
    [TestCase(PlatformType.Timus, 80, 93)]
    [TestCase(PlatformType.Timus, 200, 169)]
    [TestCase(PlatformType.Timus, 487, 350)]
    [TestCase(PlatformType.Timus, 1000, 438)]
    [TestCase(PlatformType.Timus, 2147483647, 1000)]
    [TestCase(PlatformType.Acmp, 0, 0)]
    [TestCase(PlatformType.Acmp, 1, 1)]
    [TestCase(PlatformType.Acmp, 30, 74)]
    [TestCase(PlatformType.Acmp, 50, 224)]
    [TestCase(PlatformType.Acmp, 70, 373)]
    [TestCase(PlatformType.Acmp, 85, 551)]
    [TestCase(PlatformType.Acmp, 100, 728)]
    [TestCase(PlatformType.Acmp, 101, 0)]
    public void CalculatesExpectedRate(PlatformType platform, int difficulty, int expected)
    {
        Assert.That(new ProblemRateService().CalculateRate(platform, difficulty), Is.EqualTo(expected));
    }

    [Test]
    public void RejectsUnknownPlatform()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ProblemRateService().CalculateRate((PlatformType)2, 10));
    }
}
