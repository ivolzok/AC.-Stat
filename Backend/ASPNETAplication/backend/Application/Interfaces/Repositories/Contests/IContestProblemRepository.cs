using Backend.Application.Contests.DTOs;
using Backend.Domain.Entities.Contests;

namespace Backend.Application.Interfaces.Repositories.Contests;

internal interface IContestProblemRepository
{
    void Add(
        ContestProblem contestProblem,
        CancellationToken ct);

    Task<(bool CanViewProblems, ContestProblemDetailsDto? Problem)?> GetProblemDetailsAsync(
        int groupId,
        int contestId,
        int contestProblemId,
        bool isManager,
        DateTime nowUtc,
        CancellationToken ct);
}