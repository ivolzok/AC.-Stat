using Backend.Infrastructure.ExternalServices;
using Microsoft.Extensions.Logging.Abstractions;
using Backend.Domain.Enums;
using NUnit.Framework;

namespace Tests.Infrastructure.ExternalServices;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class ProblemStatementParserFactoryTests
{
    [Test]
    public void SelectsParserAndRejectsUnsupportedPlatform()
    {
        using var http = new HttpClient(
            new StubHttpMessageHandler(_ => throw new AssertionException("Unexpected HTTP call")));
        var timus = new TimusProblemParser(http, NullLogger<TimusProblemParser>.Instance);
        var acmp = new AcmpProblemParser(http, NullLogger<AcmpProblemParser>.Instance);
        var factory = new ProblemStatementParserFactory(timus, acmp);
        Assert.That(factory.GetParser(PlatformType.Timus), Is.SameAs(timus));
        Assert.That(factory.GetParser(PlatformType.Acmp), Is.SameAs(acmp));
        Assert.Throws<ArgumentOutOfRangeException>(() => factory.GetParser((PlatformType)2));
    }
}
