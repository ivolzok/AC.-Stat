using MediatR;

namespace Backend.Application.Contests.Commands.DeleteContest;

internal sealed record DeleteContestCommand(
    int UserId,
    int GroupId,
    int ContestId
    ) : IRequest;
