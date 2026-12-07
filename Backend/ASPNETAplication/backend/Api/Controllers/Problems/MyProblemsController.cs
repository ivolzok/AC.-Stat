using Backend.Api.DTOs.Problems;
using Backend.Api.Extensions;
using Backend.Application.Problems.Commands.DeleteMyProblem;
using Backend.Application.Problems.Commands.UpdateMyProblem;
using Backend.Application.Problems.Queries.GetMyProblem;
using Backend.Application.Problems.Queries.GetMyProblems;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers.Problems;

[ApiController]
[Route("api/v1/my-problems")]
[Authorize]
public sealed class MyProblemsController : ControllerBase
{
    private readonly ISender _sender;

    public MyProblemsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    public async Task<IActionResult> GetMyProblems(CancellationToken ct)
    {
        var query = new GetMyProblemsQuery(User.GetCurrentUserId());

        var response = await _sender.Send(query, ct);

        return Ok(response);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetMyProblem(
        [FromRoute] int id,
        CancellationToken ct)
    {
        var query = new GetMyProblemQuery(User.GetCurrentUserId(), id);

        var response = await _sender.Send(query, ct);

        return Ok(response);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateMyProblem(
        [FromRoute] int id,
        [FromBody] UpdateMyProblemRequest request,
        CancellationToken ct)
    {
        var command = new UpdateMyProblemCommand(
            User.GetCurrentUserId(),
            id,
            request.TagsId,
            request.Rate!.Value);

        await _sender.Send(command, ct);

        return Ok(new
        {
            message = "Данные изменены"
        });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteMyProblem(
        [FromRoute] int id,
        CancellationToken ct)
    {
        var command = new DeleteMyProblemCommand(User.GetCurrentUserId(), id);

        await _sender.Send(command, ct);

        return Ok(new
        {
            message = "Задача удалена из личного архива"
        });
    }
}
