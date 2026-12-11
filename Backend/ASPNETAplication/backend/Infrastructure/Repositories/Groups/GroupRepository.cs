using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Domain.Entities.Groups;
using Backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Backend.Application.Groups.DTOs;
using Backend.Application.Problems.DTOs;
using Backend.Domain.Enums;
using Backend.Infrastructure.Repositories.Contests;

namespace Backend.Infrastructure.Repositories.Groups;

internal sealed class GroupRepository : IGroupRepository
{
    private readonly AppDbContext _context;

    public GroupRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<Group?> GetByIdAsync(int groupId, CancellationToken ct)
        => _context.Groups.AsTracking().SingleOrDefaultAsync(x => x.Id == groupId, ct);

    public Task<bool> ExistsAsync(int groupId, CancellationToken ct)
        => _context.Groups.AnyAsync(x => x.Id == groupId, ct);

    public void Add(Group group, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        _context.Groups.Add(group);
    }

    public void Remove(Group group)
        => _context.Groups.Remove(group);

    public async Task<IReadOnlyList<GroupDto>> GetUserGroupsAsync(int userId, CancellationToken ct)
    {
        var rows = await (from member in _context.UserToGroups.AsNoTracking()
                          join g in _context.Groups.AsNoTracking() on member.GroupId equals g.Id
                          where member.UserId == userId
                          orderby g.Id
                          select new
                          {
                              g.Id,
                              g.Name,
                              g.Description,
                              member.Role,
                              UserCount = _context.UserToGroups.Count(x => x.GroupId == g.Id)
                          }).ToListAsync(ct);

        return rows.Select(x => new GroupDto(x.Id, x.Name, x.Description,
            x.Role.ToString().ToLowerInvariant(), x.UserCount)).ToList();
    }

    public async Task<GroupResultsDto> GetGroupResultsAsync(int groupId, DateTime nowUtc, CancellationToken ct)
    {
        var students = await (from member in _context.UserToGroups.AsNoTracking()
                              join user in _context.Users.AsNoTracking() on member.UserId equals user.Id
                              where member.GroupId == groupId && member.Role == GroupRoleType.Student
                              orderby user.Id
                              select new { user.Id, user.Name }).ToListAsync(ct);

        var contests = await _context.Contests.AsNoTracking()
            .Where(x => x.GroupId == groupId && x.StartsAt <= nowUtc)
            .OrderBy(x => x.StartsAt).ThenBy(x => x.Id)
            .Select(x => new { x.Id, x.Name, x.StartsAt, x.EndsAt }).ToListAsync(ct);

        var contestIds = contests.Select(x => x.Id).ToArray();
        var problems = await (from contestProblem in _context.ContestProblems.AsNoTracking()
                              join problem in _context.Problems.AsNoTracking() on contestProblem.ProblemId equals problem.Id
                              where contestIds.Contains(contestProblem.ContestId)
                              orderby contestProblem.ContestId, contestProblem.Position
                              select new
                              {
                                  contestProblem.Id,
                                  contestProblem.ContestId,
                                  contestProblem.Position,
                                  contestProblem.Points,
                                  ProblemId = problem.Id,
                                  problem.Name,
                                  problem.Platform
                              }).ToListAsync(ct);

        var problemsByContest = problems.ToLookup(x => x.ContestId);
        var contestDtos = contests.Select(contest => new GroupResultsContestDto(
            contest.Id, contest.Name,
            problemsByContest[contest.Id].Select(x => new GroupResultsContestProblemDto(
                x.Id, ContestProblemLetter.FromPosition(x.Position),
                new ProblemSummaryDto(x.ProblemId, x.Name, x.Platform.ToString().ToLowerInvariant()),
                x.Points)).ToList())).ToList();

        var resultsByStudent = students.ToDictionary(x => x.Id,
            _ => new List<GroupResultsStudentResultDto>());

        if (students.Count > 0 && problems.Count > 0)
        {
            var studentIds = students.Select(x => x.Id).ToArray();
            var problemIds = problems.Select(x => x.ProblemId).Distinct().ToArray();
            
            var solutions = await (from solution in _context.Solutions.AsNoTracking()
                                   join problem in _context.Problems.AsNoTracking()
                                       on new { solution.Platform, solution.PlatformProblemId }
                                       equals new { problem.Platform, problem.PlatformProblemId }
                                   where studentIds.Contains(solution.UserId) && problemIds.Contains(problem.Id)
                                   select new
                                   {
                                       solution.UserId,
                                       ProblemId = problem.Id,
                                       solution.Status,
                                       solution.Attempts,
                                       solution.FirstSuccessDate
                                   }).ToListAsync(ct);

            var contestsById = contests.ToDictionary(x => x.Id);
            var problemsById = problems.ToLookup(x => x.ProblemId);
            foreach (var solution in solutions)
            {
                ct.ThrowIfCancellationRequested();
                foreach (var problem in problemsById[solution.ProblemId])
                {
                    var contest = contestsById[problem.ContestId];
                    var solvedAtContest = solution.Status == SolutionStatusType.Success &&
                        solution.FirstSuccessDate is DateTime firstSuccessDate &&
                        firstSuccessDate >= contest.StartsAt && firstSuccessDate <= contest.EndsAt;

                    resultsByStudent[solution.UserId].Add(new GroupResultsStudentResultDto(
                        contest.Id, problem.Id, solution.Status.ToString().ToLowerInvariant(),
                        solution.Attempts, solvedAtContest));
                }
            }
        }

        var studentDtos = students.Select(x => new GroupResultsStudentDto(x.Id, x.Name,
            resultsByStudent[x.Id].OrderBy(result => result.ContestId)
                .ThenBy(result => result.ContestProblemId).ToList())).ToList();

        return new GroupResultsDto(
            new GroupResultsSummaryDto(studentDtos.Count, contestDtos.Count, problems.Count),
            contestDtos, studentDtos);
    }
}
