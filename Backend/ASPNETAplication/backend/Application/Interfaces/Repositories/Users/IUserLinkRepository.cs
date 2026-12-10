using Backend.Domain.Entities.Users;
using Backend.Domain.Enums;

namespace Backend.Application.Interfaces.Repositories.Users;

internal interface IUserLinkRepository
{
    Task<UserLink?> GetAsync(
        int userId,
        PlatformType platform,
        CancellationToken ct);

    Task<IReadOnlyList<UserLink>> GetByUserIdAsync(
        int userId,
        CancellationToken ct);
    
    Task<IReadOnlyList<UserLink>> GetAllAsync(
        CancellationToken ct);

    void Add(
        UserLink userLink,
        CancellationToken ct);
}