using Backend.Application.Contests.DTOs;
using MediatR;

namespace Backend.Application.Contests.Queries.GetContest;

internal sealed record GetContestQuery(
    int UserId,
    int GroupId,
    int ContestId
    ) : IRequest<ContestDetailsDto>;
