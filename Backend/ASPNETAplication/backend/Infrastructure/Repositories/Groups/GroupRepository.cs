using System.Data;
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
        await using var transaction = await _context.Database.BeginTransactionAsync(
            IsolationLevel.RepeatableRead, ct);

        var students = await GetStudentsAsync(groupId, ct);
        var contests = await GetStartedContestsAsync(groupId, nowUtc, ct);
        var problems = await GetContestProblemsAsync(contests.Select(x => x.Id).ToArray(), ct);
        var solutions = await GetSolutionsAsync(students.Select(x => x.Id).ToArray(),
            problems.Select(x => x.ProblemId).Distinct().ToArray(), ct);

        await transaction.CommitAsync(ct);

        var contestDtos = BuildContestDtos(contests, problems);
        var studentDtos = BuildStudentDtos(students, contests, problems, solutions, ct);

        return new GroupResultsDto(
            new GroupResultsSummaryDto(studentDtos.Count, contestDtos.Count, problems.Count),
            contestDtos, studentDtos);
    }

    private Task<List<StudentRow>> GetStudentsAsync(int groupId, CancellationToken ct)
        => (from member in _context.UserToGroups.AsNoTracking()
            join user in _context.Users.AsNoTracking() on member.UserId equals user.Id
            where member.GroupId == groupId && member.Role == GroupRoleType.Student
            orderby user.Id
            select new StudentRow(user.Id, user.Name)).ToListAsync(ct);

    private Task<List<ContestRow>> GetStartedContestsAsync(int groupId, DateTime nowUtc, CancellationToken ct)
        => _context.Contests.AsNoTracking()
            .Where(x => x.GroupId == groupId && x.StartsAt <= nowUtc)
            .OrderBy(x => x.StartsAt).ThenBy(x => x.Id)
            .Select(x => new ContestRow(x.Id, x.Name, x.StartsAt, x.EndsAt)).ToListAsync(ct);

    private Task<List<ContestProblemRow>> GetContestProblemsAsync(int[] contestIds, CancellationToken ct)
        => (from contestProblem in _context.ContestProblems.AsNoTracking()
            join problem in _context.Problems.AsNoTracking() on contestProblem.ProblemId equals problem.Id
            where contestIds.Contains(contestProblem.ContestId)
            orderby contestProblem.ContestId, contestProblem.Position
            select new ContestProblemRow(contestProblem.Id, contestProblem.ContestId,
                contestProblem.Position, contestProblem.Points, problem.Id, problem.Name,
                problem.Platform)).ToListAsync(ct);

    private async Task<List<SolutionRow>> GetSolutionsAsync(int[] studentIds, int[] problemIds, CancellationToken ct)
    {
        if (studentIds.Length == 0 || problemIds.Length == 0)
            return new List<SolutionRow>();

        return await (from solution in _context.Solutions.AsNoTracking()
                      join problem in _context.Problems.AsNoTracking()
                          on new { solution.Platform, solution.PlatformProblemId }
                          equals new { problem.Platform, problem.PlatformProblemId }
                      where studentIds.Contains(solution.UserId) && problemIds.Contains(problem.Id)
                      select new SolutionRow(solution.UserId, problem.Id, solution.Status,
                          solution.Attempts, solution.FirstSuccessDate)).ToListAsync(ct);
    }

    private static List<GroupResultsContestDto> BuildContestDtos(
        IReadOnlyList<ContestRow> contests, IReadOnlyList<ContestProblemRow> problems)
    {
        var problemsByContest = problems.ToLookup(x => x.ContestId);
        return contests.Select(contest => new GroupResultsContestDto(
            contest.Id, contest.Name,
            problemsByContest[contest.Id].Select(x => new GroupResultsContestProblemDto(
                x.Id, ContestProblemLetter.FromPosition(x.Position),
                new ProblemSummaryDto(x.ProblemId, x.Name, x.Platform.ToString().ToLowerInvariant()),
                x.Points)).ToList())).ToList();
    }

    private static List<GroupResultsStudentDto> BuildStudentDtos(
        IReadOnlyList<StudentRow> students, IReadOnlyList<ContestRow> contests,
        IReadOnlyList<ContestProblemRow> problems, IReadOnlyList<SolutionRow> solutions,
        CancellationToken ct)
    {
        var resultsByStudent = students.ToDictionary(x => x.Id,
            _ => new List<GroupResultsStudentResultDto>());

        if (solutions.Count > 0)
        {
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

        return students.Select(x => new GroupResultsStudentDto(x.Id, x.Name,
            resultsByStudent[x.Id].OrderBy(result => result.ContestId)
                .ThenBy(result => result.ContestProblemId).ToList())).ToList();
    }

    private sealed record StudentRow(int Id, string Name);

    private sealed record ContestRow(int Id, string Name, DateTime StartsAt, DateTime EndsAt);

    private sealed record ContestProblemRow(int Id, int ContestId, int Position, int Points,
        int ProblemId, string Name, PlatformType Platform);

    private sealed record SolutionRow(int UserId, int ProblemId, SolutionStatusType Status,
        int Attempts, DateTime? FirstSuccessDate);
}