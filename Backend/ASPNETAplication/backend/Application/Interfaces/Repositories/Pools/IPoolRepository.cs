using Backend.Application.Pools.DTOs;
using Backend.Domain.Entities.Pools;

namespace Backend.Application.Interfaces.Repositories.Pools;

internal interface IPoolRepository
{
    Task<Pool?> GetByIdAsync(
        int userId,
        int poolId,
        CancellationToken ct);

    Task<bool> ExistsByNameAsync(
        int userId,
        string name,
        int? excludedPoolId,
        CancellationToken ct);

    void Add(
        Pool pool,
        CancellationToken ct);

    void Remove(Pool pool);

    void MarkUpdated(Pool pool);

    Task<IReadOnlyList<PoolDto>> GetUserPoolsAsync(
        int userId,
        CancellationToken ct);

    Task<PoolDetailsDto?> GetPoolDetailsAsync(
        int userId,
        int poolId,
        CancellationToken ct);
}