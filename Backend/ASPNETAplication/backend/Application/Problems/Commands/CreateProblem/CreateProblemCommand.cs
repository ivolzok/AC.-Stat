using MediatR;

namespace Backend.Application.Problems.Commands.CreateProblem;

internal sealed record CreateProblemCommand(
    int UserId,
    string Link,
    IReadOnlyList<int> TagsId,
    int Rate
    ) : IRequest;
