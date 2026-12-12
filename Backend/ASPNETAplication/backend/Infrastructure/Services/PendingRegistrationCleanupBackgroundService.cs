using Backend.Domain.Entities.Users;
using Backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Services;

internal sealed class PendingRegistrationCleanupBackgroundService : BackgroundService
{
    private static readonly TimeSpan CycleInterval = TimeSpan.FromHours(1);
    private readonly IServiceScopeFactory _scopeFactory;

    public PendingRegistrationCleanupBackgroundService(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await CleanupAsync(stoppingToken);
                }
                catch (Exception)
                {
                    stoppingToken.ThrowIfCancellationRequested();
                }

                await Task.Delay(CycleInterval, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task CleanupAsync(CancellationToken ct)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var nowUtc = DateTime.UtcNow;
        var lastAllowedCodeSentAt = nowUtc.AddSeconds(-PendingRegistration.CodeSendIntervalSeconds);

        await context.PendingRegistrations
            .Where(x => x.ExpiresAt <= nowUtc &&
                        (!x.LastCodeSentAt.HasValue || x.LastCodeSentAt.Value <= lastAllowedCodeSentAt))
            .ExecuteDeleteAsync(ct);
    }
}
