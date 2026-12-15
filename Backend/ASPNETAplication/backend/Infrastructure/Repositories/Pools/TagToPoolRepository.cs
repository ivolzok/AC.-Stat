using Backend.Application.Interfaces.Repositories.Pools;
using Backend.Domain.Entities.Pools;
using Backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories.Pools;

internal sealed class TagToPoolRepository : ITagToPoolRepository
{
    private readonly AppDbContext _context;

    public TagToPoolRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<TagToPool>> GetByPoolIdAsync(int poolId, CancellationToken ct)
        => await _context.TagToPools.AsTracking().Where(x => x.PoolId == poolId)
            .OrderBy(x => x.TagId).ToListAsync(ct);

    public void Add(TagToPool tagToPool, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        _context.TagToPools.Add(tagToPool);
    }

    public void Remove(TagToPool tagToPool)
        => _context.TagToPools.Remove(tagToPool);
}
