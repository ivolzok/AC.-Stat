namespace Backend.Application.Interfaces.Repositories.Metrics;

internal interface IMetricsRepository
{
    Task<int> GetMainMetricAsync(
        DateTime fromUtc,
        DateTime nowUtc,
        CancellationToken ct);
}
