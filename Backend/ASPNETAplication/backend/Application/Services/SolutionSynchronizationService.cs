using System.Text.RegularExpressions;
using Backend.Application.Interfaces.Parsers;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Solutions;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.ServicesDTOs;
using Backend.Domain.Entities.Solutions;
using Backend.Domain.Entities.Users;
using Backend.Domain.Enums;

namespace Backend.Application.Services;

internal sealed class SolutionSynchronizationService
{
    private readonly IUserLinkRepository _userLinkRepository;
    private readonly ISolutionRepository _solutionRepository;
    private readonly IPlatformClientFactory _platformClientFactory;
    private readonly IUnitOfWork _unitOfWork;

    public SolutionSynchronizationService(
        IUserLinkRepository userLinkRepository,
        ISolutionRepository solutionRepository,
        IPlatformClientFactory platformClientFactory,
        IUnitOfWork unitOfWork)
    {
        _userLinkRepository = userLinkRepository;
        _solutionRepository = solutionRepository;
        _platformClientFactory = platformClientFactory;
        _unitOfWork = unitOfWork;
    }

    internal async Task SynchronizeAsync(int userId, PlatformType platform, CancellationToken ct)
    {
        var userLink = await _userLinkRepository.GetAsync(userId, platform, ct);
        if (userLink is null) return;
        
        var submissions = await GetSubmissionsAsync(userLink, platform, ct);
        if (submissions.Count == 0) return;

        var platformProblemIds = submissions
            .Select(x => x.ProblemId)
            .Distinct()
            .ToArray();

        var solutions = await _solutionRepository.GetByProblemIdsAsync(
            userId, platform, platformProblemIds, ct);
        
        ApplySubmissions(userId, platform, submissions, solutions, ct);

        userLink.UpdateLastSubmissionId(submissions[0].SubmissionId);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    private async Task<IReadOnlyList<SubmissionDto>> GetSubmissionsAsync
        (UserLink userLink, PlatformType platform, CancellationToken ct)
    {
        var client = _platformClientFactory.GetPlatformClient(platform);
        var lastSubmissionId = userLink.LastSubmissionId;
        
        var submissionsUrl = GetSubmissionsUrl(userLink.AccountLink, platform);
        var submissions = await client.GetSubmissionsAsync(
            submissionsUrl, lastSubmissionId, ct);

        ct.ThrowIfCancellationRequested();

        ValidateSubmissions(submissions, lastSubmissionId, ct);
        
        return submissions;
    }

    private void ApplySubmissions(
        int userId,
        PlatformType platform,
        IReadOnlyList<SubmissionDto> submissions,
        IReadOnlyList<Solution> solutions,
        CancellationToken ct
        )
    {
        var solutionsByProblemId = solutions.ToDictionary(x => x.PlatformProblemId);
        
        // Клиент присылает submission от новых к старым
        for (var i = submissions.Count - 1; i >= 0; i--)
        {
            ct.ThrowIfCancellationRequested();
            var submission = submissions[i];
            if (solutionsByProblemId.TryGetValue(submission.ProblemId, out var solution))
            {
                if (solution.Status != SolutionStatusType.Success)
                    solution.ApplySubmission(submission.Status, submission.SubmissionTime);

                continue;
            }
            solution = new Solution(
                userId,
                platform,
                submission.ProblemId,
                submission.Status,
                submission.SubmissionTime);

            _solutionRepository.Add(solution, ct);
            solutionsByProblemId.Add(submission.ProblemId, solution);
        }
    }

    private static void ValidateSubmissions(
        IReadOnlyList<SubmissionDto> submissions,
        int lastSubmissionId,
        CancellationToken ct)
    {
        var submissionIds = new HashSet<int>();

        foreach (var submission in submissions)
        {
            ct.ThrowIfCancellationRequested();

            if (submission is null ||
                submission.SubmissionId <= 0 ||
                submission.ProblemId <= 0 ||
                !Enum.IsDefined(submission.Status) ||
                submission.SubmissionTime.Kind != DateTimeKind.Utc)
            {
                throw new InvalidOperationException("Invalid submission returned by platform client");
            }

            if (submission.SubmissionId == lastSubmissionId ||
                !submissionIds.Add(submission.SubmissionId))
            {
                throw new InvalidOperationException(
                    "Duplicate or previously processed submission returned by platform client");
            }
        }
    }
    
    private static string GetSubmissionsUrl(string accountUrl, PlatformType platform)
    {
        var match = Regex.Match(accountUrl, @"[?&]id=(\d+)(?:&|$)");

        if (!match.Success)
            throw new InvalidOperationException("Invalid account URL");

        var id = match.Groups[1].Value;

        return platform switch
        {
            PlatformType.Timus =>
                $"https://acm.timus.ru/status.aspx?author={id}",

            PlatformType.Acmp =>
                $"https://acmp.ru/index.asp?main=status&id_mem={id}",

            _ => throw new ArgumentOutOfRangeException(nameof(platform))
        };
    }
}
