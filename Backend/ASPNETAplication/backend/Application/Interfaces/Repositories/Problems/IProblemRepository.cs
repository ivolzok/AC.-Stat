using Backend.Application.Problems.DTOs;
using Backend.Domain.Entities.Problems;
using Backend.Domain.Enums;

namespace Backend.Application.Interfaces.Repositories.Problems;

internal interface IProblemRepository
{
    Task<Problem?> GetByPlatformIdAsync(
        PlatformType platform,
        int platformProblemId,
        CancellationToken ct);

    void Add(
        Problem problem,
        CancellationToken ct);

    Task<IReadOnlyList<SystemProblemDto>> GetProblemsAsync(
        CancellationToken ct);

    Task<SystemProblemDetailsDto?> GetProblemDetailsAsync(
        int userId,
        int problemId,
        CancellationToken ct);
}
