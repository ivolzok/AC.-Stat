using Backend.Domain.Entities.Problems;

namespace Backend.Application.Interfaces.Repositories.Problems;

internal interface ITagToMyProblemRepository
{
    Task<IReadOnlyList<TagToMyProblem>> GetByMyProblemIdAsync(
        int myProblemId,
        CancellationToken ct);

    Task<IReadOnlyDictionary<int, int>> GetTagUsageCountsAsync(
        int problemId,
        CancellationToken ct);

    void Add(
        TagToMyProblem tagToMyProblem,
        CancellationToken ct);

    void Remove(TagToMyProblem tagToMyProblem);
}
