using Backend.Domain.Entities.Tags;

namespace Backend.Application.Interfaces.Repositories.Tags;

internal interface ITagRepository
{
    Task<Tag?> GetByIdAsync(
        int tagId,
        CancellationToken ct);

    Task<IReadOnlyList<Tag>> GetAllAsync(
        CancellationToken ct);

    Task<IReadOnlyList<int>> GetExistingIdsAsync(
        IReadOnlyCollection<int> tagIds,
        CancellationToken ct);
}
