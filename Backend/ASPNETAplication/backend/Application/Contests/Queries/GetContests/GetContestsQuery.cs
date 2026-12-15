using Backend.Application.Contests.DTOs;
using MediatR;

namespace Backend.Application.Contests.Queries.GetContests;

internal sealed record GetContestsQuery(
    int UserId,
    int GroupId
    ) : IRequest<IReadOnlyList<ContestDto>>;
