using Backend.Application.Contests.DTOs;
using Backend.Domain.Entities.Contests;

namespace Backend.Application.Interfaces.Repositories.Contests;

internal interface IContestRepository
{
    Task<Contest?> GetByIdAsync(
        int groupId,
        int contestId,
        CancellationToken ct);

    Task<ContestDetailsDto?> GetContestDetailsAsync(
        int groupId,
        int contestId,
        bool isManager,
        DateTime nowUtc,
        CancellationToken ct);

    Task<bool> ExistsByNameAsync(
        int groupId,
        string name,
        int? excludedContestId,
        CancellationToken ct);

    void Add(
        Contest contest,
        CancellationToken ct);

    void Remove(Contest contest);

    Task<IReadOnlyList<ContestDto>> GetGroupContestsAsync(
        int groupId,
        CancellationToken ct);
}