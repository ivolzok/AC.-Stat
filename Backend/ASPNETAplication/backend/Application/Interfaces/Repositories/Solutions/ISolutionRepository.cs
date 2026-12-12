using Backend.Domain.Entities.Solutions;
using Backend.Domain.Enums;

namespace Backend.Application.Interfaces.Repositories.Solutions;

internal interface ISolutionRepository
{
    Task<IReadOnlyList<Solution>> GetByProblemIdsAsync(
        int userId,
        PlatformType platform,
        IReadOnlyCollection<int> platformProblemIds,
        CancellationToken ct);

    Task<IReadOnlyList<Solution>> GetByUserAndPlatformAsync(
        int userId,
        PlatformType platform,
        CancellationToken ct);

    void Add(
        Solution solution,
        CancellationToken ct);

    void Remove(Solution solution);
}
