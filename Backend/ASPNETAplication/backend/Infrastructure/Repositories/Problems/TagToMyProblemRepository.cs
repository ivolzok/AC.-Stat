using Backend.Application.Interfaces.Repositories.Problems;
using Backend.Domain.Entities.Problems;
using Backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories.Problems;

internal sealed class TagToMyProblemRepository : ITagToMyProblemRepository
{
    private readonly AppDbContext _context;

    public TagToMyProblemRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<TagToMyProblem>> GetByMyProblemIdAsync(int myProblemId, CancellationToken ct)
        => await _context.TagToMyProblems.AsTracking()
            .Where(x => x.MyProblemId == myProblemId).OrderBy(x => x.TagId).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<int, int>> GetTagUsageCountsAsync(int problemId, CancellationToken ct)
        => await _context.TagToMyProblems.AsNoTracking()
            .Where(x => x.MyProblem.ProblemId == problemId)
            .GroupBy(x => x.TagId)
            .Select(x => new { TagId = x.Key, Count = x.Count() })
            .ToDictionaryAsync(x => x.TagId, x => x.Count, ct);

    public void Add(TagToMyProblem tagToMyProblem, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        _context.TagToMyProblems.Add(tagToMyProblem);
    }

    public void Remove(TagToMyProblem tagToMyProblem)
        => _context.TagToMyProblems.Remove(tagToMyProblem);
}
