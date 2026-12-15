using Backend.Application.Pools.DTOs;
using MediatR;

namespace Backend.Application.Pools.Queries.GetPools;

internal sealed record GetPoolsQuery(
    int UserId
    ) : IRequest<IReadOnlyList<PoolDto>>;
