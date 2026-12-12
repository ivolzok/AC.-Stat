using System.Diagnostics;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Services;
using Backend.Domain.Enums;

namespace Backend.Infrastructure.Services;

internal sealed class SolutionSynchronizationBackgroundService : BackgroundService
{
    private static readonly TimeSpan CycleInterval = TimeSpan.FromMinutes(15);
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SolutionSynchronizationBackgroundService> _logger;

    public SolutionSynchronizationBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<SolutionSynchronizationBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.WhenAll(
            RunPlatformAsync(PlatformType.Timus, stoppingToken),
            RunPlatformAsync(PlatformType.Acmp, stoppingToken));

    private async Task RunPlatformAsync(PlatformType platform, CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                var delay = CycleInterval;
                var stopwatch = Stopwatch.StartNew();
                _logger.LogInformation("Synchronization cycle started. Platform: {Platform}", platform);
                try
                {
                    await SynchronizePlatformAsync(platform, ct);
                    _logger.LogInformation(
                        "Synchronization cycle completed. Platform: {Platform}; ElapsedMs: {ElapsedMs}",
                        platform, stopwatch.ElapsedMilliseconds);
                }
                catch (RequestException ex) when (IsRateLimited(ex))
                {
                    delay = TimeSpan.FromSeconds(Math.Max(
                        ex.RetryAfterSeconds!.Value, CycleInterval.TotalSeconds));
                    ct.ThrowIfCancellationRequested();
                    _logger.LogWarning(
                        "Synchronization cycle stopped by HTTP 429. Platform: {Platform}; ElapsedMs: {ElapsedMs}; NextCycleDelaySeconds: {DelaySeconds}",
                        platform, stopwatch.ElapsedMilliseconds, delay.TotalSeconds);
                }
                catch (Exception ex)
                {
                    ct.ThrowIfCancellationRequested();
                    _logger.LogError(
                        "Synchronization cycle failed. Platform: {Platform}; ElapsedMs: {ElapsedMs}; Exception: {ExceptionType}; Cause: {CauseType}; SQLSTATE: {SqlState}; Stack: {StackTrace}",
                        platform, stopwatch.ElapsedMilliseconds, ex.GetType().FullName,
                        ex.GetBaseException().GetType().FullName,
                        (ex.GetBaseException() as System.Data.Common.DbException)?.SqlState, ex.StackTrace);
                }

                await WaitAsync(delay, ct);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
    }

    private async Task SynchronizePlatformAsync(PlatformType platform, CancellationToken ct)
    {
        int[] userIds;
        await using (var scope = _scopeFactory.CreateAsyncScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IUserLinkRepository>();
            var links = await repository.GetAllAsync(ct);
            userIds = links.Where(x => x.Platform == platform)
                .Select(x => x.UserId)
                .ToArray();
        }

        _logger.LogInformation("Synchronization accounts loaded. Platform: {Platform}; Accounts: {Count}",
            platform, userIds.Length);

        var completed = 0;
        var failed = 0;
        foreach (var userId in userIds)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                await SynchronizeAccountAsync(userId, platform, ct);
                completed++;
            }
            catch (RequestException ex) when (IsRateLimited(ex))
            {
                // 429 завершает весь текущий цикл этой площадки.
                ct.ThrowIfCancellationRequested();
                _logger.LogWarning("Account synchronization rate limited. Platform: {Platform}; UserId: {UserId}",
                    platform, userId);
                throw;
            }
            catch (RequestException ex) when (ex.Error is RequestError.ServiceUnavailable or RequestError.Conflict)
            {
                ct.ThrowIfCancellationRequested();
                failed++;
                _logger.LogWarning(
                    "Account synchronization failed. Platform: {Platform}; UserId: {UserId}; Reason: {Reason}",
                    platform, userId, ex.Error);
            }
            catch (Exception ex)
            {
                ct.ThrowIfCancellationRequested();
                failed++;
                _logger.LogError(
                    "Account synchronization failed. Platform: {Platform}; UserId: {UserId}; Exception: {ExceptionType}; Cause: {CauseType}; SQLSTATE: {SqlState}; Stack: {StackTrace}",
                    platform, userId, ex.GetType().FullName, ex.GetBaseException().GetType().FullName,
                    (ex.GetBaseException() as System.Data.Common.DbException)?.SqlState, ex.StackTrace);
            }
        }

        _logger.LogInformation(
            "Synchronization accounts processed. Platform: {Platform}; Completed: {Completed}; Failed: {Failed}",
            platform, completed, failed);
    }

    private async Task SynchronizeAccountAsync(int userId, PlatformType platform, CancellationToken ct)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<SolutionSynchronizationService>();
        await service.SynchronizeAsync(userId, platform, ct);
    }

    private static bool IsRateLimited(RequestException ex) =>
        ex.Error == RequestError.ServiceUnavailable && ex.RetryAfterSeconds.HasValue;

    private static async Task WaitAsync(TimeSpan delay, CancellationToken ct)
    {
        // Длинный Retry-After разбиваем на допустимые для Task.Delay интервалы.
        var maxDelay = TimeSpan.FromDays(1);
        while (delay > maxDelay)
        {
            await Task.Delay(maxDelay, ct);
            delay -= maxDelay;
        }
        await Task.Delay(delay, ct);
    }
}