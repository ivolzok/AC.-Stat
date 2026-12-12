using Backend.Application.Interfaces.Repositories.Solutions;
using Backend.Domain.Entities.Solutions;
using Backend.Domain.Enums;
using Backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories.Solutions;

internal sealed class SolutionRepository : ISolutionRepository
{
    private readonly AppDbContext _context;

    public SolutionRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Solution>> GetByProblemIdsAsync(
        int userId,
        PlatformType platform,
        IReadOnlyCollection<int> platformProblemIds,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (platformProblemIds.Count == 0)
            return Array.Empty<Solution>();

        var ids = platformProblemIds.ToArray();

        return await _context.Solutions.AsTracking()
            .Where(x => x.UserId == userId && x.Platform == platform && ids.Contains(x.PlatformProblemId))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Solution>> GetByUserAndPlatformAsync(
        int userId, PlatformType platform, CancellationToken ct)
        => await _context.Solutions.AsTracking()
            .Where(x => x.UserId == userId && x.Platform == platform)
            .ToListAsync(ct);

    public void Add(Solution solution, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        _context.Solutions.Add(solution);
    }

    public void Remove(Solution solution)
        => _context.Solutions.Remove(solution);
}
