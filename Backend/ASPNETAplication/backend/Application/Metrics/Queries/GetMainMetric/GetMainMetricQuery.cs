using Backend.Application.Metrics.DTOs;
using MediatR;

namespace Backend.Application.Metrics.Queries.GetMainMetric;

internal sealed record GetMainMetricQuery : IRequest<MainMetricDto>;
