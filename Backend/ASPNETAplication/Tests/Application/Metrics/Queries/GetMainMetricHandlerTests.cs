using Backend.Application.Interfaces.Repositories.Metrics;
using Backend.Application.Metrics.Queries.GetMainMetric;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Metrics.Queries;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class GetMainMetricHandlerTests : HandlerTestBase
{
    private readonly Mock<IMetricsRepository> _metricsRepository = new(MockBehavior.Strict);

    private GetMainMetricHandler CreateHandler() => new(_metricsRepository.Object);

    [Test]
    public async Task HandleQueriesLastFourteenDaysInUtc()
    {
        var request = new GetMainMetricQuery();
        var before = DateTime.UtcNow;
        DateTime from = default;
        DateTime to = default;

        _metricsRepository.Setup(x => x.GetMainMetricAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), Ct))
            .Callback<DateTime, DateTime, CancellationToken>((start, end, _) => { from = start; to = end; })
            .ReturnsAsync(7);

        var result = await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(result.GroupsCount, Is.EqualTo(7));
        Assert.That(to.Kind, Is.EqualTo(DateTimeKind.Utc));
        Assert.That(from.Kind, Is.EqualTo(DateTimeKind.Utc));
        Assert.That(to, Is.InRange(before, DateTime.UtcNow));
        Assert.That(to - from, Is.EqualTo(TimeSpan.FromDays(14)));
    }
}
