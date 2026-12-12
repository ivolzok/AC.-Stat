using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Services;
using Backend.Domain.Enums;

namespace Backend.Infrastructure.Services;

internal sealed class SolutionSynchronizationBackgroundService : BackgroundService
{
    private static readonly TimeSpan CycleInterval = TimeSpan.FromMinutes(15);
    private readonly IServiceScopeFactory _scopeFactory;

    public SolutionSynchronizationBackgroundService(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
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
                try
                {
                    await SynchronizePlatformAsync(platform, ct);
                }
                catch (RequestException ex) when (IsRateLimited(ex))
                {
                    delay = TimeSpan.FromSeconds(Math.Max(
                        ex.RetryAfterSeconds!.Value, CycleInterval.TotalSeconds));
                }
                catch (Exception)
                {
                    ct.ThrowIfCancellationRequested();
                    // Ошибка получения списка привязок. Повтор в следующем цикле.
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

        foreach (var userId in userIds)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                await SynchronizeAccountAsync(userId, platform, ct);
            }
            catch (RequestException ex) when (IsRateLimited(ex))
            {
                // 429 завершает весь текущий цикл этой площадки.
                throw;
            }
            catch (Exception)
            {
                ct.ThrowIfCancellationRequested();
            }
        }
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
