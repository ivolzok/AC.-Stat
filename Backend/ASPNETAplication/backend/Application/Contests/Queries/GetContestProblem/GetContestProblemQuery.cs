using Backend.Application.Contests.DTOs;
using MediatR;

namespace Backend.Application.Contests.Queries.GetContestProblem;

internal sealed record GetContestProblemQuery(
    int UserId,
    int GroupId,
    int ContestId,
    int ContestProblemId
    ) : IRequest<ContestProblemDetailsDto>;
