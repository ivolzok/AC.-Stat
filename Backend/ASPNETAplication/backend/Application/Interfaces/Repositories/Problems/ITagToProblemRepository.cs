using Backend.Domain.Entities.Problems;

namespace Backend.Application.Interfaces.Repositories.Problems;

internal interface ITagToProblemRepository
{
    Task<IReadOnlyList<TagToProblem>> GetByProblemIdAsync(
        int problemId,
        CancellationToken ct);

    void Add(
        TagToProblem tagToProblem,
        CancellationToken ct);

    void Remove(TagToProblem tagToProblem);
}
