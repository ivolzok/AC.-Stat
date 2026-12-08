using Backend.Api.DTOs.Contests;
using Backend.Api.Extensions;
using Backend.Application.Contests.Commands.CreateContest;
using Backend.Application.Contests.Commands.DeleteContest;
using Backend.Application.Contests.Commands.UpdateContest;
using Backend.Application.Contests.DTOs;
using Backend.Application.Contests.Queries.GetContest;
using Backend.Application.Contests.Queries.GetContestProblem;
using Backend.Application.Contests.Queries.GetContests;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers.Contests;

[ApiController]
[Route("api/v1/groups/{groupId:int}/contests")]
[Authorize]
public sealed class ContestsController : ControllerBase
{
    private readonly ISender _sender;

    public ContestsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    public async Task<IActionResult> GetContests([FromRoute] int groupId, CancellationToken ct)
    {
        var query = new GetContestsQuery(User.GetCurrentUserId(), groupId);

        var response = await _sender.Send(query, ct);

        return Ok(response);
    }

    [HttpPost]
    public async Task<IActionResult> CreateContest(
        [FromRoute] int groupId,
        [FromBody] CreateContestRequest request,
        CancellationToken ct)
    {
        var problems = request.Pool.Problems
            .Select(problem => new ContestProblemPointsDto(
                problem!.MyProblemId!.Value,
                problem!.Points!.Value))
            .ToArray();

        var command = new CreateContestCommand(
            User.GetCurrentUserId(),
            groupId,
            request.Name.Trim(),
            request.Description.Trim(),
            request.StartsAt!.Value,
            request.EndsAt!.Value,
            request.Pool.Id!.Value,
            problems);

        await _sender.Send(command, ct);

        return StatusCode(StatusCodes.Status201Created, new
        {
            message = "контест создан"
        });
    }

    [HttpGet("{contestId:int}")]
    public async Task<IActionResult> GetContest(
        [FromRoute] int groupId,
        [FromRoute] int contestId,
        CancellationToken ct)
    {
        var query = new GetContestQuery(User.GetCurrentUserId(), groupId, contestId);

        var response = await _sender.Send(query, ct);

        return Ok(response);
    }

    [HttpPut("{contestId:int}")]
    public async Task<IActionResult> UpdateContest(
        [FromRoute] int groupId,
        [FromRoute] int contestId,
        [FromBody] UpdateContestRequest request,
        CancellationToken ct)
    {
        var command = new UpdateContestCommand(
            User.GetCurrentUserId(),
            groupId,
            contestId,
            request.Name.Trim(),
            request.Description.Trim(),
            request.StartsAt!.Value,
            request.EndsAt!.Value);

        await _sender.Send(command, ct);

        return Ok(new
        {
            message = "Контест обновлен"
        });
    }

    [HttpDelete("{contestId:int}")]
    public async Task<IActionResult> DeleteContest(
        [FromRoute] int groupId,
        [FromRoute] int contestId,
        CancellationToken ct)
    {
        var command = new DeleteContestCommand(User.GetCurrentUserId(), groupId, contestId);

        await _sender.Send(command, ct);

        return Ok(new
        {
            message = "Контест удален"
        });
    }

    [HttpGet("{contestId:int}/problems/{contestProblemId:int}")]
    public async Task<IActionResult> GetContestProblem(
        [FromRoute] int groupId,
        [FromRoute] int contestId,
        [FromRoute] int contestProblemId,
        CancellationToken ct)
    {
        var query = new GetContestProblemQuery(
            User.GetCurrentUserId(), groupId, contestId, contestProblemId);

        var response = await _sender.Send(query, ct);

        return Ok(response);
    }
}
