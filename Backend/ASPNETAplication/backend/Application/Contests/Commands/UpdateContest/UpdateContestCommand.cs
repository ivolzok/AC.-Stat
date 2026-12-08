using MediatR;

namespace Backend.Application.Contests.Commands.UpdateContest;

internal sealed record UpdateContestCommand(
    int UserId,
    int GroupId,
    int ContestId,
    string Name,
    string Description,
    DateTime StartsAt,
    DateTime EndsAt
    ) : IRequest;
