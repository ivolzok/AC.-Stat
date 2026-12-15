using Backend.Application.Groups.DTOs;
using MediatR;

namespace Backend.Application.Groups.Queries.GetGroupResults;

internal sealed record GetGroupResultsQuery(
    int UserId,
    int GroupId
    ) : IRequest<GroupResultsDto>;
