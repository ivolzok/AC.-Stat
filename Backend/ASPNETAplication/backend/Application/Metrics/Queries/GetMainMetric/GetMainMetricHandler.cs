using Backend.Application.Interfaces.Repositories.Metrics;
using Backend.Application.Metrics.DTOs;
using MediatR;

namespace Backend.Application.Metrics.Queries.GetMainMetric;

internal sealed class GetMainMetricHandler : IRequestHandler<GetMainMetricQuery, MainMetricDto>
{
    private const int PeriodDays = 14;
    private readonly IMetricsRepository _metricsRepository;

    public GetMainMetricHandler(IMetricsRepository metricsRepository)
    {
        _metricsRepository = metricsRepository;
    }

    public async Task<MainMetricDto> Handle(GetMainMetricQuery request, CancellationToken ct)
    {
        var nowUtc = DateTime.UtcNow;
        var fromUtc = nowUtc.AddDays(-PeriodDays);

        var groupsCount = await _metricsRepository.GetMainMetricAsync(fromUtc, nowUtc, ct);

        return new MainMetricDto(groupsCount);
    }
}
