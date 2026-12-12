using Backend.Domain.Entities.Users;
using Backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Services;

internal sealed class PendingRegistrationCleanupBackgroundService : BackgroundService
{
    private static readonly TimeSpan CycleInterval = TimeSpan.FromHours(1);
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PendingRegistrationCleanupBackgroundService> _logger;

    public PendingRegistrationCleanupBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<PendingRegistrationCleanupBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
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
                catch (Exception ex)
                {
                    stoppingToken.ThrowIfCancellationRequested();
                    _logger.LogError(
                        "Expired registrations cleanup failed. Exception: {ExceptionType}; Cause: {CauseType}; SQLSTATE: {SqlState}; Stack: {StackTrace}",
                        ex.GetType().FullName, ex.GetBaseException().GetType().FullName,
                        (ex.GetBaseException() as System.Data.Common.DbException)?.SqlState, ex.StackTrace);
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

        var deletedCount = await context.PendingRegistrations
            .Where(x => x.ExpiresAt <= nowUtc &&
                        (!x.LastCodeSentAt.HasValue || x.LastCodeSentAt.Value <= lastAllowedCodeSentAt))
            .ExecuteDeleteAsync(ct);

        _logger.LogInformation("Expired registrations cleanup completed. Deleted: {Count}", deletedCount);
    }
}