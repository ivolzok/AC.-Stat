using Backend.Application.Interfaces.Repositories.Problems;
using Backend.Domain.Entities.Problems;
using Backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories.Problems;

internal sealed class TagToProblemRepository : ITagToProblemRepository
{
    private readonly AppDbContext _context;

    public TagToProblemRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<TagToProblem>> GetByProblemIdAsync(int problemId, CancellationToken ct)
        => await _context.TagToProblems.AsTracking()
            .Where(x => x.ProblemId == problemId).OrderBy(x => x.TagId).ToListAsync(ct);

    public void Add(TagToProblem tagToProblem, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        _context.TagToProblems.Add(tagToProblem);
    }

    public void Remove(TagToProblem tagToProblem)
        => _context.TagToProblems.Remove(tagToProblem);
}
