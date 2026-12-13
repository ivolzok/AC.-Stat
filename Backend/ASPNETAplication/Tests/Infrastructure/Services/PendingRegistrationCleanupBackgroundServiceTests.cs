using Backend.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Tests.TestSupport;
using Moq;
using NUnit.Framework;

namespace Tests.Infrastructure.Services;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class PendingRegistrationCleanupBackgroundServiceTests
{
    [Test]
    public async Task HandlesFailedScopeAndStopsWithoutWaitingAnHour()
    {
        var scopes = new Mock<IServiceScopeFactory>(MockBehavior.Strict);

        scopes.Setup(x => x.CreateScope()).Throws(new InvalidOperationException("Scope unavailable"));

        var logger = new RecordingLogger<PendingRegistrationCleanupBackgroundService>();
        using var service = new PendingRegistrationCleanupBackgroundService(scopes.Object, logger);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        await service.StartAsync(timeout.Token).ConfigureAwait(false);

        await service.StopAsync(timeout.Token).ConfigureAwait(false);

        scopes.Verify(x => x.CreateScope(), Times.Once);
        scopes.VerifyNoOtherCalls();
        var entry = logger.Entries.Single();
        Assert.That(entry.Level, Is.EqualTo(LogLevel.Error));
        Assert.That(entry.Properties["ExceptionType"], Is.EqualTo(typeof(InvalidOperationException).FullName));
        Assert.That(entry.Properties["CauseType"], Is.EqualTo(typeof(InvalidOperationException).FullName));
        Assert.That(entry.Message, Does.StartWith("Expired registrations cleanup failed."));
    }

}
