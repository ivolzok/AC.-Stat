using Backend.Application.Interfaces.Repositories.Tags;
using Backend.Domain.Entities.Tags;
using Backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories.Tags;

internal sealed class TagRepository : ITagRepository
{
    private readonly AppDbContext _context;

    public TagRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<Tag?> GetByIdAsync(int tagId, CancellationToken ct)
        => _context.Tags.AsNoTracking().SingleOrDefaultAsync(x => x.Id == tagId, ct);

    public async Task<IReadOnlyList<Tag>> GetAllAsync(CancellationToken ct)
        => await _context.Tags.AsNoTracking().OrderBy(x => x.Id).ToListAsync(ct);

    public async Task<bool> AllTagsExistAsync(IReadOnlyCollection<int> tagIds, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var ids = tagIds.Distinct().ToArray();
        if (ids.Length == 0)
            return true;

        return await _context.Tags.CountAsync(x => ids.Contains(x.Id), ct) == ids.Length;
    }
}
