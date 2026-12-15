using Backend.Application.Metrics.Queries.GetMainMetric;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers.Metrics;

[ApiController]
[Route("api/v1/metrics")]
[AllowAnonymous]
public sealed class MetricsController : ControllerBase
{
    private readonly ISender _sender;

    public MetricsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet("main")]
    public async Task<IActionResult> GetMainMetric(CancellationToken ct)
    {
        var query = new GetMainMetricQuery();

        var response = await _sender.Send(query, ct);

        return Ok(response);
    }
}
