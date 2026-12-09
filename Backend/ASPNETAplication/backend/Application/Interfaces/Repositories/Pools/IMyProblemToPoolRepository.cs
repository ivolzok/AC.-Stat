using Backend.Domain.Entities.Pools;

namespace Backend.Application.Interfaces.Repositories.Pools;

internal interface IMyProblemToPoolRepository
{
    Task<IReadOnlyList<MyProblemToPool>> GetByPoolIdAsync(
        int poolId,
        CancellationToken ct);

    void Add(
        MyProblemToPool myProblemToPool,
        CancellationToken ct);

    void Remove(MyProblemToPool myProblemToPool);
}
