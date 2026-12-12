using Backend.Application.Interfaces.Repositories.Users;
using Backend.Domain.Entities.Users;
using Backend.Domain.Enums;
using Backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories.Users;

internal sealed class UserRepository : IUserRepository
{
    private readonly AppDbContext _context;

    public UserRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<User?> GetByIdAsync(int userId, CancellationToken ct)
        => _context.Users.AsTracking().SingleOrDefaultAsync(x => x.Id == userId, ct);

    public Task<User?> GetByEmailAsync(string email, CancellationToken ct)
        => _context.Users.AsTracking().SingleOrDefaultAsync(x => x.Email == email, ct);

    public Task<bool> ExistsByEmailAsync(string email, CancellationToken ct)
        => _context.Users.AnyAsync(x => x.Email == email, ct);

    public Task<bool> ExistsByIdAsync(int userId, CancellationToken ct)
        => _context.Users.AnyAsync(x => x.Id == userId, ct);

    public Task<bool> IsTeacherAsync(int userId, CancellationToken ct)
        => _context.Users.AnyAsync(x => x.Id == userId && x.Status == UserStatusType.Teacher, ct);

    public void Add(User user, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        _context.Users.Add(user);
    }
}
