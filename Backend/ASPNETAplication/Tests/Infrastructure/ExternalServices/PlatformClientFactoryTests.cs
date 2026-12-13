using Backend.Infrastructure.ExternalServices;
using Backend.Application.Interfaces.Parsers;
using Backend.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;

namespace Tests.Infrastructure.ExternalServices;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class PlatformClientFactoryTests
{
    [TestCase(PlatformType.Timus, "Timus")]
    [TestCase(PlatformType.Acmp, "Acmp")]
    public void ResolvesExactKey(PlatformType platform, string key)
    {
        var provider = new Mock<IKeyedServiceProvider>(MockBehavior.Strict);
        var client = new Mock<IPlatformClient>(MockBehavior.Strict);

        provider.Setup(x => x.GetRequiredKeyedService(typeof(IPlatformClient), key)).Returns(client.Object);

        var factory = new PlatformClientFactory(provider.Object);
        Assert.That(factory.GetPlatformClient(platform), Is.SameAs(client.Object));

        provider.Verify(x => x.GetRequiredKeyedService(typeof(IPlatformClient), key), Times.Once);
    }
}
