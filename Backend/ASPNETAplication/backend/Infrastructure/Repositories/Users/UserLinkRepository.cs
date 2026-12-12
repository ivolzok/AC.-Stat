using Backend.Application.Interfaces.Repositories.Users;
using Backend.Domain.Entities.Users;
using Backend.Domain.Enums;
using Backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories.Users;

internal sealed class UserLinkRepository : IUserLinkRepository
{
    private readonly AppDbContext _context;

    public UserLinkRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<UserLink?> GetAsync(int userId, PlatformType platform, CancellationToken ct)
        => _context.UserLinks.AsTracking().SingleOrDefaultAsync(
            x => x.UserId == userId && x.Platform == platform, ct);

    public async Task<IReadOnlyList<UserLink>> GetByUserIdAsync(int userId, CancellationToken ct)
        => await _context.UserLinks.AsNoTracking()
            .Where(x => x.UserId == userId)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<UserLink>> GetAllAsync(CancellationToken ct)
        => await _context.UserLinks.AsNoTracking().ToListAsync(ct);

    public void Add(UserLink userLink, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        _context.UserLinks.Add(userLink);
    }
}
