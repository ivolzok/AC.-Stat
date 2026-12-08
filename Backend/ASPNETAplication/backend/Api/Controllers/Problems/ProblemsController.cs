using Backend.Api.DTOs.Problems;
using Backend.Api.Extensions;
using Backend.Application.Problems.Commands.CreateProblem;
using Backend.Application.Problems.Queries.GetProblem;
using Backend.Application.Problems.Queries.GetProblems;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers.Problems;

[ApiController]
[Route("api/v1/problems")]
[Authorize]
public sealed class ProblemsController : ControllerBase
{
    private readonly ISender _sender;

    public ProblemsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    public async Task<IActionResult> GetProblems(CancellationToken ct)
    {
        var query = new GetProblemsQuery(User.GetCurrentUserId());

        var response = await _sender.Send(query, ct);

        return Ok(response);
    }

    [HttpGet("{problemId:int}")]
    public async Task<IActionResult> GetProblem(
        [FromRoute] int problemId,
        CancellationToken ct)
    {
        var query = new GetProblemQuery(User.GetCurrentUserId(), problemId);

        var response = await _sender.Send(query, ct);

        return Ok(response);
    }

    [HttpPost]
    public async Task<IActionResult> CreateProblem(
        [FromBody] CreateProblemRequest request,
        CancellationToken ct)
    {
        var command = new CreateProblemCommand(
            User.GetCurrentUserId(),
            request.Link.Trim(),
            request.TagsId,
            request.Rate!.Value);

        await _sender.Send(command, ct);

        return StatusCode(StatusCodes.Status201Created, new
        {
            message = "Задача добавлена"
        });
    }
}
