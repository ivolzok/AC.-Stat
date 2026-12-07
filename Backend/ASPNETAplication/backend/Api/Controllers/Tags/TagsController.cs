using Backend.Application.Tags.Queries.GetTag;
using Backend.Application.Tags.Queries.GetTags;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers.Tags;

[ApiController]
[Route("api/v1/tags")]
[Authorize]
public sealed class TagsController : ControllerBase
{
    private readonly ISender _sender;

    public TagsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    public async Task<IActionResult> GetTags(CancellationToken ct)
    {
        var query = new GetTagsQuery();

        var response = await _sender.Send(query, ct);

        return Ok(response);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetTag([FromRoute] int id, CancellationToken ct)
    {
        var query = new GetTagQuery(id);

        var response = await _sender.Send(query, ct);

        return Ok(response);
    }
}