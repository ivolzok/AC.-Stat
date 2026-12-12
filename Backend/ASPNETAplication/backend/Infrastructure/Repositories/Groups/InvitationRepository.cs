using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Domain.Entities.Groups;
using Backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories.Groups;

internal sealed class InvitationRepository : IInvitationRepository
{
    private readonly AppDbContext _context;

    public InvitationRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<Invitation?> GetByIdAsync(int groupId, int invitationId, CancellationToken ct)
        => _context.Invitations.AsTracking()
            .SingleOrDefaultAsync(x => x.GroupId == groupId && x.Id == invitationId, ct);

    public Task<Invitation?> GetByTokenAsync(string token, CancellationToken ct)
        => _context.Invitations.AsTracking().SingleOrDefaultAsync(x => x.Token == token, ct);

    public async Task<IReadOnlyList<Invitation>> GetActiveByGroupIdAsync(int groupId, CancellationToken ct)
        => await _context.Invitations.AsNoTracking()
            .Where(x => x.GroupId == groupId && x.UsesCount < x.MaxUses)
            .OrderBy(x => x.Id).ToListAsync(ct);

    public void Add(Invitation invitation, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        _context.Invitations.Add(invitation);
    }

    public void Remove(Invitation invitation)
        => _context.Invitations.Remove(invitation);
}
