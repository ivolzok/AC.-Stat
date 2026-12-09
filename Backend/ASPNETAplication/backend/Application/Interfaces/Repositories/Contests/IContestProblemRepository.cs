using Backend.Application.Contests.DTOs;
using Backend.Domain.Entities.Contests;

namespace Backend.Application.Interfaces.Repositories.Contests;

internal interface IContestProblemRepository
{
    void Add(
        ContestProblem contestProblem,
        CancellationToken ct);

    Task<int> CountByContestIdAsync(
        int contestId,
        CancellationToken ct);

    Task<IReadOnlyList<ContestProblemDto>> GetContestProblemsAsync(
        int contestId,
        CancellationToken ct);

    Task<ContestProblemDetailsDto?> GetProblemDetailsAsync(
        int contestId,
        int contestProblemId,
        CancellationToken ct);
}
