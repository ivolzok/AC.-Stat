using Backend.Application.Interfaces.Repositories.Pools;
using Backend.Domain.Entities.Pools;
using Backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories.Pools;

internal sealed class MyProblemToPoolRepository : IMyProblemToPoolRepository
{
    private readonly AppDbContext _context;

    public MyProblemToPoolRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<MyProblemToPool>> GetByPoolIdAsync(int poolId, CancellationToken ct)
        => await _context.MyProblemToPools.AsTracking().Where(x => x.PoolId == poolId)
            .OrderBy(x => x.Position).ThenBy(x => x.MyProblemId).ToListAsync(ct);

    public void Add(MyProblemToPool myProblemToPool, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        _context.MyProblemToPools.Add(myProblemToPool);
    }

    public void Remove(MyProblemToPool myProblemToPool)
        => _context.MyProblemToPools.Remove(myProblemToPool);
}
