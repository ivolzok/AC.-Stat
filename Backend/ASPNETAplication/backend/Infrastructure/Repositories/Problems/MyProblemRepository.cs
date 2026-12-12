using Backend.Application.Interfaces.Repositories.Problems;
using Backend.Domain.Entities.Problems;
using Backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Backend.Application.Problems.DTOs;

namespace Backend.Infrastructure.Repositories.Problems;

internal sealed class MyProblemRepository : IMyProblemRepository
{
    private readonly AppDbContext _context;

    public MyProblemRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<MyProblem?> GetByIdAsync(int userId, int myProblemId, CancellationToken ct)
        => _context.MyProblems.AsTracking().SingleOrDefaultAsync(x => x.UserId == userId && x.Id == myProblemId, ct);

    public Task<bool> ExistsAsync(int userId, int problemId, CancellationToken ct)
        => _context.MyProblems.AnyAsync(x => x.UserId == userId && x.ProblemId == problemId, ct);

    public void Add(MyProblem myProblem, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        _context.MyProblems.Add(myProblem);
    }

    public void Remove(MyProblem myProblem)
        => _context.MyProblems.Remove(myProblem);

    public void MarkUpdated(MyProblem myProblem)
        => _context.Entry(myProblem).Property(x => x.UpdatedAt).IsModified = true;

    public async Task<IReadOnlyList<MyProblemDto>> GetMyProblemsAsync(int userId, CancellationToken ct)
    {
        var rows = await _context.MyProblems.AsNoTracking().Where(x => x.UserId == userId)
            .OrderBy(x => x.Id)
            .Select(x => new
            {
                x.Id, x.Rate, ProblemId = x.Problem.Id, x.Problem.Name, x.Problem.Platform,
                Tags = (from relation in _context.TagToMyProblems
                        join tag in _context.Tags on relation.TagId equals tag.Id
                        where relation.MyProblemId == x.Id
                        orderby tag.Id
                        select tag.Name).ToList()
            }).ToListAsync(ct);

        return rows.Select(x => new MyProblemDto(x.Id,
            new ProblemSummaryDto(x.ProblemId, x.Name, x.Platform.ToString().ToLowerInvariant()),
            x.Rate, x.Tags)).ToList();
    }

    public async Task<MyProblemDetailsDto?> GetMyProblemDetailsAsync(int userId, int myProblemId, CancellationToken ct)
    {
        var row = await _context.MyProblems.AsNoTracking().Where(x => x.UserId == userId && x.Id == myProblemId)
            .AsSingleQuery()
            .Select(x => new
            {
                x.Id, x.Rate,
                ProblemId = x.Problem.Id, x.Problem.Name, x.Problem.Link, x.Problem.Platform,
                SystemRate = x.Problem.Rate,
                SystemTags = (from relation in _context.TagToProblems
                              join tag in _context.Tags on relation.TagId equals tag.Id
                              where relation.ProblemId == x.ProblemId
                              orderby tag.Id
                              select tag.Name).ToList(),
                Tags = (from relation in _context.TagToMyProblems
                        join tag in _context.Tags on relation.TagId equals tag.Id
                        where relation.MyProblemId == x.Id
                        orderby tag.Id
                        select tag.Name).ToList()
            }).SingleOrDefaultAsync(ct);

        return row is null 
            ? null 
            : new MyProblemDetailsDto(row.Id,
            new SystemProblemDto(row.ProblemId, row.Name, row.Link,
                row.Platform.ToString().ToLowerInvariant(), row.SystemRate, row.SystemTags),
            row.Rate, row.Tags);
    }

    public async Task<bool> AllMyProblemsExistAsync(int userId, IReadOnlyCollection<int> myProblemIds, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var ids = myProblemIds.Distinct().ToArray();
        if (ids.Length == 0)
            return true;

        return await _context.MyProblems.CountAsync(x => x.UserId == userId && ids.Contains(x.Id), ct) == ids.Length;
    }
}