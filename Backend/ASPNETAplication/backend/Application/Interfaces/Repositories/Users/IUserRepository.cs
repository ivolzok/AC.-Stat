using Backend.Domain.Entities.Users;

namespace Backend.Application.Interfaces.Repositories.Users;

internal interface IUserRepository
{
    Task<User?> GetByIdAsync(
        int userId,
        CancellationToken ct);

    Task<User?> GetByEmailAsync(
        string email,
        CancellationToken ct);

    Task<bool> ExistsByEmailAsync(
        string email,
        CancellationToken ct);
    
    Task<bool> ExistsByIdAsync(
        int userId,
        CancellationToken ct);

    Task<bool> IsTeacherAsync(
        int userId,
        CancellationToken ct);

    void Add(
        User user,
        CancellationToken ct);
}