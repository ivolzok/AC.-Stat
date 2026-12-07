using MediatR;

namespace Backend.Application.Problems.Commands.UpdateMyProblem;

internal sealed record UpdateMyProblemCommand(
    int UserId,
    int MyProblemId,
    IReadOnlyList<int> TagsId,
    int Rate
    ) : IRequest;
