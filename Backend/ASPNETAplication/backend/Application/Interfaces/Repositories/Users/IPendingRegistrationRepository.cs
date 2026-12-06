using Backend.Domain.Entities.Users;

namespace Backend.Application.Interfaces.Repositories.Users;

internal interface IPendingRegistrationRepository
{
    Task<PendingRegistration?> GetByEmailAsync(
        string email,
        CancellationToken ct);

    void Add(
        PendingRegistration registration,
        CancellationToken ct);

    void Remove(PendingRegistration registration);
}