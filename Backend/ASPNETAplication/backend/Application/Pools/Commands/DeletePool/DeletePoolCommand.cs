using MediatR;

namespace Backend.Application.Pools.Commands.DeletePool;

internal sealed record DeletePoolCommand(
    int UserId,
    int PoolId
    ) : IRequest;
