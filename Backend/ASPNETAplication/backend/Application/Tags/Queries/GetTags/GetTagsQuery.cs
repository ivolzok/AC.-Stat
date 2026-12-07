using Backend.Application.Tags.DTOs;
using MediatR;

namespace Backend.Application.Tags.Queries.GetTags;

internal sealed record GetTagsQuery 
    : IRequest<IReadOnlyList<TagDto>>;