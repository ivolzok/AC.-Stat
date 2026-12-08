using Backend.Domain.Entities.Pools;

namespace Backend.Application.Interfaces.Repositories.Pools;

internal interface ITagToPoolRepository
{
    Task<IReadOnlyList<TagToPool>> GetByPoolIdAsync(
        int poolId,
        CancellationToken ct);

    void Add(
        TagToPool tagToPool,
        CancellationToken ct);

    void Remove(TagToPool tagToPool);
}
