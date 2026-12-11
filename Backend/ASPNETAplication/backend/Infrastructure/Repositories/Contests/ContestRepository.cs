using Backend.Application.Interfaces.Repositories.Contests;
using Backend.Domain.Entities.Contests;
using Backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Backend.Application.Contests.DTOs;

namespace Backend.Infrastructure.Repositories.Contests;

internal sealed class ContestRepository : IContestRepository
{
    private readonly AppDbContext _context;

    public ContestRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<Contest?> GetByIdAsync(int groupId, int contestId, CancellationToken ct)
        => _context.Contests.AsTracking().SingleOrDefaultAsync(x => x.GroupId == groupId && x.Id == contestId, ct);

    public Task<bool> ExistsByNameAsync(int groupId, string name, int? excludedContestId, CancellationToken ct)
    {
        var query = _context.Contests.Where(x => x.GroupId == groupId && x.Name == name);
        if (excludedContestId is int id)
            query = query.Where(x => x.Id != id);
        return query.AnyAsync(ct);
    }

    public void Add(Contest contest, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        _context.Contests.Add(contest);
    }

    public void Remove(Contest contest)
        => _context.Contests.Remove(contest);

    public async Task<IReadOnlyList<ContestDto>> GetGroupContestsAsync(int groupId, CancellationToken ct)
        => await _context.Contests.AsNoTracking().Where(x => x.GroupId == groupId)
            .OrderBy(x => x.StartsAt).ThenBy(x => x.Id)
            .Select(x => new ContestDto(x.Id, x.Name, x.Description,
                _context.ContestProblems.Count(p => p.ContestId == x.Id), x.StartsAt, x.EndsAt))
            .ToListAsync(ct);
}
