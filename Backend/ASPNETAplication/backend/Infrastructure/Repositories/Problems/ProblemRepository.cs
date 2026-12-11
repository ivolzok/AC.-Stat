using Backend.Application.Interfaces.Repositories.Problems;
using Backend.Domain.Entities.Problems;
using Backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Backend.Application.Problems.DTOs;
using Backend.Domain.Enums;

namespace Backend.Infrastructure.Repositories.Problems;

internal sealed class ProblemRepository : IProblemRepository
{
    private readonly AppDbContext _context;

    public ProblemRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<Problem?> GetByPlatformIdAsync(PlatformType platform, int platformProblemId, CancellationToken ct)
        => _context.Problems.AsTracking()
            .SingleOrDefaultAsync(x => x.Platform == platform && x.PlatformProblemId == platformProblemId, ct);

    public void Add(Problem problem, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        _context.Problems.Add(problem);
    }

    public async Task<IReadOnlyList<SystemProblemDto>> GetProblemsAsync(CancellationToken ct)
    {
        var rows = await _context.Problems.AsNoTracking().OrderBy(x => x.Id)
            .Select(x => new
            {
                x.Id, x.Name, x.Link, x.Platform, x.Rate,
                Tags = (from relation in _context.TagToProblems
                        join tag in _context.Tags on relation.TagId equals tag.Id
                        where relation.ProblemId == x.Id
                        orderby tag.Id
                        select tag.Name).ToList()
            }).ToListAsync(ct);

        return rows.Select(x => new SystemProblemDto(x.Id, x.Name, x.Link,
            x.Platform.ToString().ToLowerInvariant(), x.Rate, x.Tags)).ToList();
    }

    public async Task<SystemProblemDetailsDto?> GetProblemDetailsAsync(int userId, int problemId, CancellationToken ct)
    {
        var row = await _context.Problems.AsNoTracking().Where(x => x.Id == problemId)
            .Select(x => new
            {
                x.Id, x.Name, x.Link, x.Platform, x.Rate, x.Statement,
                Tags = (from relation in _context.TagToProblems
                        join tag in _context.Tags on relation.TagId equals tag.Id
                        where relation.ProblemId == x.Id
                        orderby tag.Id
                        select tag.Name).ToList(),
                IsForked = _context.MyProblems.Any(p => p.UserId == userId && p.ProblemId == x.Id)
            }).SingleOrDefaultAsync(ct);

        return row is null ? null : new SystemProblemDetailsDto(row.Id, row.Name, row.Link,
            row.Platform.ToString().ToLowerInvariant(), row.Rate, row.Tags, row.Statement, row.IsForked);
    }
}
