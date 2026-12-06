namespace Backend.Application.Interfaces;

internal interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct);
}