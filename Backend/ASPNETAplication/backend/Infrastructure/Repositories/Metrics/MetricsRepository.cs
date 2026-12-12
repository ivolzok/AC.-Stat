using Backend.Application.Interfaces.Repositories.Metrics;
using Backend.Domain.Enums;
using Backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories.Metrics;

internal sealed class MetricsRepository : IMetricsRepository
{
    private readonly AppDbContext _context;

    public MetricsRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<int> GetMainMetricAsync(
        DateTime fromUtc, DateTime nowUtc, CancellationToken ct)
    {
        var groupIds =
            from contest in _context.Contests.AsNoTracking()
            where contest.CreatedAt >= fromUtc && contest.CreatedAt <= nowUtc
            where (from contestProblem in _context.ContestProblems
                   join problem in _context.Problems
                       on contestProblem.ProblemId equals problem.Id
                   join solution in _context.Solutions
                       on new { problem.Platform, problem.PlatformProblemId }
                       equals new { solution.Platform, solution.PlatformProblemId }
                   where contestProblem.ContestId == contest.Id
                         && solution.Status == SolutionStatusType.Success
                         && solution.FirstSuccessDate.HasValue
                         && solution.FirstSuccessDate.Value >= contest.StartsAt
                         && solution.FirstSuccessDate.Value <= contest.EndsAt
                         && solution.FirstSuccessDate.Value <= nowUtc
                         && _context.UserToGroups.Any(member =>
                             member.GroupId == contest.GroupId
                             && member.UserId == solution.UserId
                             && member.Role == GroupRoleType.Student)
                   select solution.Id).Any()
            select contest.GroupId;

        return groupIds.Distinct().CountAsync(ct);
    }
}
