using Backend.Application.Tags.DTOs;
using MediatR;

namespace Backend.Application.Tags.Queries.GetTag;

internal sealed record GetTagQuery(
    int TagId
    ) : IRequest<TagDto>;