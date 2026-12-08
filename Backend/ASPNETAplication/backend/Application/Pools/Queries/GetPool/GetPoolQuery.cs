using Backend.Application.Pools.DTOs;
using MediatR;

namespace Backend.Application.Pools.Queries.GetPool;

internal sealed record GetPoolQuery(
    int UserId,
    int PoolId
    ) : IRequest<PoolDetailsDto>;
