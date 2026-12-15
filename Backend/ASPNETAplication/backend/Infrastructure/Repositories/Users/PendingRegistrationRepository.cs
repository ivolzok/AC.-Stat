using Backend.Application.Interfaces.Repositories.Users;
using Backend.Domain.Entities.Users;
using Backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories.Users;

internal sealed class PendingRegistrationRepository : IPendingRegistrationRepository
{
    private readonly AppDbContext _context;

    public PendingRegistrationRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<PendingRegistration?> GetByEmailAsync(string email, CancellationToken ct)
        => _context.PendingRegistrations.AsTracking().SingleOrDefaultAsync(x => x.Email == email, ct);

    public void Add(PendingRegistration registration, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        _context.PendingRegistrations.Add(registration);
    }

    public void Remove(PendingRegistration registration)
        => _context.PendingRegistrations.Remove(registration);
}
