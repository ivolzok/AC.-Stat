using Backend.Application.Interfaces.Repositories.Contests;
using Backend.Domain.Entities.Contests;
using Backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Backend.Application.Contests.DTOs;

namespace Backend.Infrastructure.Repositories.Contests;

internal sealed class ContestProblemRepository : IContestProblemRepository
{
    private readonly AppDbContext _context;

    public ContestProblemRepository(AppDbContext context)
    {
        _context = context;
    }

    public void Add(ContestProblem contestProblem, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        _context.ContestProblems.Add(contestProblem);
    }

    public Task<int> CountByContestIdAsync(int contestId, CancellationToken ct)
        => _context.ContestProblems.CountAsync(x => x.ContestId == contestId, ct);

    public async Task<IReadOnlyList<ContestProblemDto>> GetContestProblemsAsync(int contestId, CancellationToken ct)
    {
        var rows = await (from contestProblem in _context.ContestProblems.AsNoTracking()
                          join problem in _context.Problems.AsNoTracking() on contestProblem.ProblemId equals problem.Id
                          where contestProblem.ContestId == contestId
                          orderby contestProblem.Position
                          select new
                          {
                              contestProblem.Id, contestProblem.Position, contestProblem.Rate,
                              contestProblem.Tags, contestProblem.Points,
                              ProblemId = problem.Id, problem.Name, problem.Link, problem.Platform
                          }).ToListAsync(ct);

        return rows.Select(x => new ContestProblemDto(x.Id, ContestProblemLetter.FromPosition(x.Position),
            new ContestProblemInfoDto(x.ProblemId, x.Name, x.Link, x.Platform.ToString().ToLowerInvariant()),
            x.Rate, x.Tags, x.Points)).ToList();
    }

    public async Task<ContestProblemDetailsDto?> GetProblemDetailsAsync
        (int contestId, int contestProblemId, CancellationToken ct)
    {
        var row = await (from contestProblem in _context.ContestProblems.AsNoTracking()
                         join problem in _context.Problems.AsNoTracking() on contestProblem.ProblemId equals problem.Id
                         where contestProblem.ContestId == contestId && contestProblem.Id == contestProblemId
                         select new
                         {
                             contestProblem.Id, contestProblem.Position, contestProblem.Rate,
                             contestProblem.Tags, contestProblem.Points,
                             ProblemId = problem.Id, problem.Name, problem.Link, problem.Platform, problem.Statement
                         }).SingleOrDefaultAsync(ct);

        return row is null 
            ? null 
            : new ContestProblemDetailsDto(row.Id,
            ContestProblemLetter.FromPosition(row.Position),
            new ContestProblemStatementDto(row.ProblemId, row.Name, row.Link,
                row.Platform.ToString().ToLowerInvariant(), row.Statement),
            row.Rate, row.Tags, row.Points);
    }
}
