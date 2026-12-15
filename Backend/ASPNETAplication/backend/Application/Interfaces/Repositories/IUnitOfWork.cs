namespace Backend.Application.Interfaces.Repositories;

internal interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct);
}