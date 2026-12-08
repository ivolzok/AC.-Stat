using MediatR;

namespace Backend.Application.Pools.Commands.CreatePool;

internal sealed record CreatePoolCommand(
    int UserId,
    string Name,
    string Description,
    IReadOnlyList<int> TagsId,
    IReadOnlyList<int> MyProblemsId
    ) : IRequest;
