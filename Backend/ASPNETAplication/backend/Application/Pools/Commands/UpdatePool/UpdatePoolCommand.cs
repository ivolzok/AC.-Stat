using MediatR;

namespace Backend.Application.Pools.Commands.UpdatePool;

internal sealed record UpdatePoolCommand(
    int UserId,
    int PoolId,
    string Name,
    string Description,
    IReadOnlyList<int> TagsId,
    IReadOnlyList<int> MyProblemsId
    ) : IRequest;
