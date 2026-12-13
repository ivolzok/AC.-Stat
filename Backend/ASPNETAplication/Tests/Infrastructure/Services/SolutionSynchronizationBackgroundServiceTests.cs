using Backend.Application.Exceptions;
using Tests.TestSupport;
using Backend.Infrastructure.Services;
using System.Collections.Concurrent;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Interfaces.Repositories.Solutions;
using Backend.Application.Interfaces.Parsers;
using Backend.Application.Services;
using Backend.Domain.Entities.Users;
using Backend.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;

namespace Tests.Infrastructure.Services;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class SolutionSynchronizationBackgroundServiceTests
{
    [Test]
    public async Task ProcessesBothPlatformsAndStopsWithoutWaitingForNextCycle()
    {
        var links = new Mock<IUserLinkRepository>(MockBehavior.Strict);
        var solutions = new Mock<ISolutionRepository>(MockBehavior.Strict);
        var factory = new Mock<IPlatformClientFactory>(MockBehavior.Strict);
        var unit = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var seen = new ConcurrentQueue<(int UserId, PlatformType Platform)>();
        var completed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        ArrangeObservedAccounts(links, seen, completed);
        using var provider = CreateProvider(links, solutions, factory, unit);
        using var service = new SolutionSynchronizationBackgroundService(
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<SolutionSynchronizationBackgroundService>.Instance);
        await RunUntilCompletedAsync(service, completed).ConfigureAwait(false);

        Assert.That(
            seen,
            Is.EquivalentTo(new[] { (7, PlatformType.Timus), (8, PlatformType.Acmp), (9, PlatformType.Timus) }));
        Assert.That(
            seen.Where(x => x.Platform == PlatformType.Timus).Select(x => x.UserId),
            Is.EqualTo(new[] { 7, 9 }));

        links.Verify(x => x.GetAllAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
        factory.VerifyNoOtherCalls();
        solutions.VerifyNoOtherCalls();
        unit.VerifyNoOtherCalls();
    }

    private static ServiceProvider CreateProvider(Mock<IUserLinkRepository> links) => CreateProvider(
        links,
        new Mock<ISolutionRepository>(MockBehavior.Strict),
        new Mock<IPlatformClientFactory>(MockBehavior.Strict),
        new Mock<IUnitOfWork>(MockBehavior.Strict));

    private static async Task StartAndStopAsync(SolutionSynchronizationBackgroundService service)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        await service.StartAsync(timeout.Token).ConfigureAwait(false);

        await service.StopAsync(timeout.Token).ConfigureAwait(false);
    }

    [Test]
    public async Task IsolatesAccountFailuresAndReportsCountsPerPlatform()
    {
        var links = ArrangeAccountsWithFailures();

        using var provider = CreateProvider(links);
        var logger = new RecordingLogger<SolutionSynchronizationBackgroundService>();
        using var service = new SolutionSynchronizationBackgroundService(
            provider.GetRequiredService<IServiceScopeFactory>(),
            logger);

        await StartAndStopAsync(service).ConfigureAwait(false);

        AssertAccountFailureLogs(logger);

        links.Verify(x => x.GetAsync(4, PlatformType.Timus, It.IsAny<CancellationToken>()), Times.Once);
        links.Verify(x => x.GetAsync(5, PlatformType.Acmp, It.IsAny<CancellationToken>()), Times.Once);
    }

    private static void AssertPlatformCounts(
        RecordingLogger<SolutionSynchronizationBackgroundService> logger,
        PlatformType platform,
        int completed,
        int failed)
    {
        var entry = logger.Entries.Single(
            x => x.Message.StartsWith("Synchronization accounts processed.", StringComparison.Ordinal)
                && Equals(x.Properties["Platform"], platform));
        Assert.That(entry.Level, Is.EqualTo(LogLevel.Information));
        Assert.That(entry.Properties["Completed"], Is.EqualTo(completed));
        Assert.That(entry.Properties["Failed"], Is.EqualTo(failed));
    }

    [TestCase(120, 900)]
    [TestCase(1800, 1800)]
    public async Task RateLimitStopsOnlyAffectedPlatformAndUsesMinimumCycleDelay(int retry, int expectedDelay)
    {
        var links = new Mock<IUserLinkRepository>(MockBehavior.Strict);

        links.Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new[]
        {
            new UserLink(1, PlatformType.Timus, "one"),
            new UserLink(2, PlatformType.Timus, "two"),
            new UserLink(3, PlatformType.Acmp, "three")
        });

        links.Setup(x => x.GetAsync(1, PlatformType.Timus, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RequestException(
                RequestError.ServiceUnavailable,
                "limited",
                retryAfterSeconds: retry));

        links.Setup(x => x.GetAsync(3, PlatformType.Acmp, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserLink?)null);

        using var provider = CreateProvider(links);
        var logger = new RecordingLogger<SolutionSynchronizationBackgroundService>();
        using var service = new SolutionSynchronizationBackgroundService(
            provider.GetRequiredService<IServiceScopeFactory>(),
            logger);

        await StartAndStopAsync(service).ConfigureAwait(false);

        links.Verify(x => x.GetAsync(1, PlatformType.Timus, It.IsAny<CancellationToken>()), Times.Once);
        links.Verify(x => x.GetAsync(2, PlatformType.Timus, It.IsAny<CancellationToken>()), Times.Never);
        links.Verify(x => x.GetAsync(3, PlatformType.Acmp, It.IsAny<CancellationToken>()), Times.Once);
        AssertRateLimitLogs(logger, expectedDelay);
    }

    [TestCase(RequestError.ServiceUnavailable, 120)]
    [TestCase(RequestError.Conflict, null)]
    public async Task CancellationDuringAccountFailureIsNotLoggedAsFailure(RequestError error, int? retry)
    {
        using var cancellation = new CancellationTokenSource();
        var links = new Mock<IUserLinkRepository>(MockBehavior.Strict);

        links.Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new UserLink(1, PlatformType.Timus, "one") });

        links.Setup(x => x.GetAsync(1, PlatformType.Timus, It.IsAny<CancellationToken>()))
            .Callback(cancellation.Cancel)
                .ThrowsAsync(new RequestException(error, "cancelled", retryAfterSeconds: retry));

        using var provider = CreateProvider(links);
        var logger = new RecordingLogger<SolutionSynchronizationBackgroundService>();
        using var service = new SolutionSynchronizationBackgroundService(
            provider.GetRequiredService<IServiceScopeFactory>(),
            logger);

        await service.StartAsync(cancellation.Token).ConfigureAwait(false);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        await service.StopAsync(timeout.Token).ConfigureAwait(false);

        Assert.That(logger.Entries.Where(x => x.Level is LogLevel.Warning or LogLevel.Error), Is.Empty);

        links.Verify(x => x.GetAsync(1, PlatformType.Timus, It.IsAny<CancellationToken>()), Times.Once);
        links.Verify(x => x.GetAllAsync(It.IsAny<CancellationToken>()), Times.Once);
        links.VerifyNoOtherCalls();
    }

    [Test]
    public async Task StopsBeforeNextAccountWhenPreviousAccountCancelsCycle()
    {
        using var cancellation = new CancellationTokenSource();
        var links = new Mock<IUserLinkRepository>(MockBehavior.Strict);

        links.Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new[]
        {
            new UserLink(1, PlatformType.Timus, "one"),
            new UserLink(2, PlatformType.Timus, "two")
        });

        links.Setup(x => x.GetAsync(1, PlatformType.Timus, It.IsAny<CancellationToken>()))
            .Callback(cancellation.Cancel).ReturnsAsync((UserLink?)null);

        using var provider = CreateProvider(links);
        var logger = new RecordingLogger<SolutionSynchronizationBackgroundService>();
        using var service = new SolutionSynchronizationBackgroundService(
            provider.GetRequiredService<IServiceScopeFactory>(),
            logger);

        await service.StartAsync(cancellation.Token).ConfigureAwait(false);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        await service.StopAsync(timeout.Token).ConfigureAwait(false);

        links.Verify(x => x.GetAsync(1, PlatformType.Timus, It.IsAny<CancellationToken>()), Times.Once);
        links.Verify(x => x.GetAsync(2, PlatformType.Timus, It.IsAny<CancellationToken>()), Times.Never);
        links.Verify(x => x.GetAllAsync(It.IsAny<CancellationToken>()), Times.Once);
        links.VerifyNoOtherCalls();
        Assert.That(logger.Entries.Where(x => x.Level is LogLevel.Warning or LogLevel.Error), Is.Empty);
    }

    private static Mock<IUserLinkRepository> ArrangeAccountsWithFailures()
    {
        var links = new Mock<IUserLinkRepository>(MockBehavior.Strict);

        links.Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new[]
        {
            new UserLink(1, PlatformType.Timus, "one"),
            new UserLink(2, PlatformType.Timus, "two"),
            new UserLink(3, PlatformType.Timus, "three"),
            new UserLink(4, PlatformType.Timus, "four"),
            new UserLink(5, PlatformType.Acmp, "five")
        });

        links.Setup(x => x.GetAsync(1, PlatformType.Timus, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RequestException(RequestError.ServiceUnavailable, "unavailable"));

        links.Setup(x => x.GetAsync(2, PlatformType.Timus, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RequestException(RequestError.Conflict, "conflict"));

        links.Setup(x => x.GetAsync(3, PlatformType.Timus, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("unexpected"));

        links.Setup(x => x.GetAsync(4, PlatformType.Timus, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserLink?)null);

        links.Setup(x => x.GetAsync(5, PlatformType.Acmp, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserLink?)null);

        return links;
    }

    private void AssertAccountFailureLogs(RecordingLogger<SolutionSynchronizationBackgroundService> logger)
    {
        Assert.That(
            logger.Entries.Count(x => x.Message.StartsWith(
                "Synchronization cycle started.",
                StringComparison.Ordinal)),
            Is.EqualTo(2));
        Assert.That(
            logger.Entries.Count(
                x => x.Message.StartsWith("Synchronization cycle completed.", StringComparison.Ordinal)),
            Is.EqualTo(2));
        Assert.That(
            logger.Entries.Count(
                x => x.Message.StartsWith("Synchronization accounts loaded.", StringComparison.Ordinal)),
            Is.EqualTo(2));
        Assert.That(
            logger.Entries.Where(x => x.Level == LogLevel.Warning).Select(x => x.Properties["Reason"]),
            Is.EqualTo(new object[] { RequestError.ServiceUnavailable, RequestError.Conflict }));
        var unexpected = logger.Entries.Single(x => x.Level == LogLevel.Error);
        Assert.That(unexpected.Properties["UserId"], Is.EqualTo(3));
        Assert.That(
            unexpected.Properties["ExceptionType"],
            Is.EqualTo(typeof(InvalidOperationException).FullName));
        Assert.That(unexpected.Message, Does.StartWith("Account synchronization failed."));
        AssertPlatformCounts(logger, PlatformType.Timus, 1, 3);
        AssertPlatformCounts(logger, PlatformType.Acmp, 1, 0);
    }

    private void AssertRateLimitLogs(
        RecordingLogger<SolutionSynchronizationBackgroundService> logger,
        int expectedDelay)
    {
        var accountLog = logger.Entries.Single(
            x => x.Message.StartsWith("Account synchronization rate limited.", StringComparison.Ordinal));
        Assert.That(accountLog.Level, Is.EqualTo(LogLevel.Warning));
        Assert.That(accountLog.Properties["UserId"], Is.EqualTo(1));
        var cycleLog = logger.Entries.Single(
            x => x.Message.StartsWith("Synchronization cycle stopped by HTTP 429.", StringComparison.Ordinal));
        Assert.That(cycleLog.Level, Is.EqualTo(LogLevel.Warning));
        Assert.That(cycleLog.Properties["DelaySeconds"], Is.EqualTo((double)expectedDelay));
        Assert.That(cycleLog.Properties["Platform"], Is.EqualTo(PlatformType.Timus));
        AssertPlatformCounts(logger, PlatformType.Acmp, 1, 0);
    }

    private static ServiceProvider CreateProvider(
        Mock<IUserLinkRepository> links,
        Mock<ISolutionRepository> solutions,
        Mock<IPlatformClientFactory> factory,
        Mock<IUnitOfWork> unit)
    {
        return new ServiceCollection()
            .AddSingleton(links.Object)
            .AddSingleton(solutions.Object)
            .AddSingleton(factory.Object)
            .AddSingleton(unit.Object)
            .AddSingleton<ILogger<SolutionSynchronizationService>>(NullLogger<SolutionSynchronizationService>.Instance)
            .AddScoped<SolutionSynchronizationService>()
            .BuildServiceProvider();
    }

    private static void ArrangeObservedAccounts(
        Mock<IUserLinkRepository> links,
        ConcurrentQueue<(int UserId, PlatformType Platform)> seen,
        TaskCompletionSource completed)
    {
        var accounts = new[]
        {
            new UserLink(7, PlatformType.Timus, "timus"),
            new UserLink(8, PlatformType.Acmp, "acmp"),
            new UserLink(9, PlatformType.Timus, "timus2")
        };

        links.Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(accounts);

        links.Setup(x => x.GetAsync(It.IsAny<int>(), It.IsAny<PlatformType>(), It.IsAny<CancellationToken>()))
            .Returns((int user, PlatformType platform, CancellationToken _) =>
            {
                seen.Enqueue((user, platform));
                if (seen.Count == 3) completed.TrySetResult();
                return Task.FromResult<UserLink?>(null);
            });
    }

    private static async Task RunUntilCompletedAsync(
        SolutionSynchronizationBackgroundService service,
        TaskCompletionSource completed)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        await service.StartAsync(timeout.Token).ConfigureAwait(false);
        try
        {
            await completed.Task.WaitAsync(timeout.Token).ConfigureAwait(false);
        }
        finally
        {
            await service.StopAsync(timeout.Token).ConfigureAwait(false);
        }
    }
}
