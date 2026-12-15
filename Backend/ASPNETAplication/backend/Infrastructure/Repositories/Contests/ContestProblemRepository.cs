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

    public async Task<(bool CanViewProblems, ContestProblemDetailsDto? Problem)?> GetProblemDetailsAsync(
        int groupId, int contestId, int contestProblemId, bool isManager, DateTime nowUtc, CancellationToken ct)
    {
        var contest = await _context.Contests.AsNoTracking()
            .Where(x => x.GroupId == groupId && x.Id == contestId)
            .AsSingleQuery()
            .Select(x => new
            {
                x.Id,
                CanViewProblems = isManager || x.StartsAt <= nowUtc,
                Problems = (from contestProblem in _context.ContestProblems
                            join problem in _context.Problems on contestProblem.ProblemId equals problem.Id
                            where contestProblem.ContestId == x.Id && contestProblem.Id == contestProblemId
                                  && (isManager || x.StartsAt <= nowUtc)
                            select new
                            {
                                contestProblem.Id, contestProblem.Position, contestProblem.Rate,
                                contestProblem.Tags, contestProblem.Points,
                                ProblemId = problem.Id, problem.Name, problem.Link, problem.Platform, problem.Statement
                            }).ToList()
            }).SingleOrDefaultAsync(ct);

        if (contest is null) return null;
        if (!contest.CanViewProblems) return (false, null);

        var row = contest.Problems.SingleOrDefault();
        if (row is null) return (true, null);

        return (true, new ContestProblemDetailsDto(row.Id,
            ContestProblemLetter.FromPosition(row.Position),
            new ContestProblemStatementDto(row.ProblemId, row.Name, row.Link,
                row.Platform.ToString().ToLowerInvariant(), row.Statement),
            row.Rate, row.Tags, row.Points));
    }
}