using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Domain.Entities.Groups;
using Backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Backend.Application.Groups.DTOs;

namespace Backend.Infrastructure.Repositories.Groups;

internal sealed class GroupMemberRepository : IGroupMemberRepository
{
    private readonly AppDbContext _context;

    public GroupMemberRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<UserToGroup?> GetAsync(int userId, int groupId, CancellationToken ct)
        => _context.UserToGroups.AsTracking()
            .SingleOrDefaultAsync(x => x.UserId == userId && x.GroupId == groupId, ct);

    public Task<bool> ExistsAsync(int userId, int groupId, CancellationToken ct)
        => _context.UserToGroups.AnyAsync(x => x.UserId == userId && x.GroupId == groupId, ct);

    public async Task<IReadOnlyList<UserToGroup>> GetByUserIdAsync(int userId, CancellationToken ct)
        => await _context.UserToGroups.AsNoTracking()
            .Where(x => x.UserId == userId).OrderBy(x => x.GroupId).ToListAsync(ct);

    public async Task<IReadOnlyList<UserToGroup>> GetByGroupIdAsync(int groupId, CancellationToken ct)
        => await _context.UserToGroups.AsNoTracking()
            .Where(x => x.GroupId == groupId).OrderBy(x => x.UserId).ToListAsync(ct);

    public Task<int> CountByGroupIdAsync(int groupId, CancellationToken ct)
        => _context.UserToGroups.CountAsync(x => x.GroupId == groupId, ct);

    public void Add(UserToGroup member, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        _context.UserToGroups.Add(member);
    }

    public void Remove(UserToGroup member)
        => _context.UserToGroups.Remove(member);

    public async Task<IReadOnlyList<MemberDto>> GetMembersAsync(int groupId, CancellationToken ct)
    {
        var rows = await (from member in _context.UserToGroups.AsNoTracking()
                          join user in _context.Users.AsNoTracking() on member.UserId equals user.Id
                          where member.GroupId == groupId
                          orderby user.Id
                          select new { user.Id, user.Name, member.Role }).ToListAsync(ct);

        return rows.Select(x => new MemberDto(x.Id, x.Name, x.Role.ToString().ToLowerInvariant())).ToList();
    }
}
