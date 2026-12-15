using Backend.Application.Contests.DTOs;
using MediatR;

namespace Backend.Application.Contests.Commands.CreateContest;

internal sealed record CreateContestCommand(
    int UserId,
    int GroupId,
    string Name,
    string Description,
    DateTime StartsAt,
    DateTime EndsAt,
    int PoolId,
    IReadOnlyList<ContestProblemPointsDto> Problems
    ) : IRequest;
