using Backend.Api.DTOs.Pools;
using Backend.Api.Extensions;
using Backend.Application.Pools.Commands.CreatePool;
using Backend.Application.Pools.Commands.DeletePool;
using Backend.Application.Pools.Commands.UpdatePool;
using Backend.Application.Pools.Queries.GetPool;
using Backend.Application.Pools.Queries.GetPools;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers.Pools;

[ApiController]
[Route("api/v1/pools")]
[Authorize]
public sealed class PoolsController : ControllerBase
{
    private readonly ISender _sender;

    public PoolsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    public async Task<IActionResult> GetPools(CancellationToken ct)
    {
        var query = new GetPoolsQuery(User.GetCurrentUserId());

        var response = await _sender.Send(query, ct);

        return Ok(response);
    }

    [HttpPost]
    public async Task<IActionResult> CreatePool(
        [FromBody] SavePoolRequest request,
        CancellationToken ct)
    {
        var command = new CreatePoolCommand(
            User.GetCurrentUserId(),
            request.Pool.Name.Trim(),
            request.Pool.Description.Trim(),
            request.Pool.TagsId,
            request.Pool.MyProblemsId);

        await _sender.Send(command, ct);

        return StatusCode(StatusCodes.Status201Created, new
        {
            message = "Пулл создан"
        });
    }

    [HttpGet("{poolId:int}")]
    public async Task<IActionResult> GetPool([FromRoute] int poolId, CancellationToken ct)
    {
        var query = new GetPoolQuery(User.GetCurrentUserId(), poolId);

        var response = await _sender.Send(query, ct);

        return Ok(response);
    }

    [HttpPut("{poolId:int}")]
    public async Task<IActionResult> UpdatePool(
        [FromRoute] int poolId,
        [FromBody] SavePoolRequest request,
        CancellationToken ct)
    {
        var command = new UpdatePoolCommand(
            User.GetCurrentUserId(),
            poolId,
            request.Pool.Name.Trim(),
            request.Pool.Description.Trim(),
            request.Pool.TagsId,
            request.Pool.MyProblemsId);

        await _sender.Send(command, ct);

        return Ok(new
        {
            message = "Пулл изменен"
        });
    }

    [HttpDelete("{poolId:int}")]
    public async Task<IActionResult> DeletePool([FromRoute] int poolId, CancellationToken ct)
    {
        var command = new DeletePoolCommand(User.GetCurrentUserId(), poolId);

        await _sender.Send(command, ct);

        return Ok(new
        {
            message = "Пулл удалён"
        });
    }
}
