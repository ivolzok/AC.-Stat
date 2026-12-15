using MediatR;

namespace Backend.Application.Problems.Commands.DeleteMyProblem;

internal sealed record DeleteMyProblemCommand(
    int UserId,
    int MyProblemId
    ) : IRequest;
