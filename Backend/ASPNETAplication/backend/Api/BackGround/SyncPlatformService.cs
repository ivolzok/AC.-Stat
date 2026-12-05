using Backend.Application.SyncUserSolutions;
using Backend.Domain.Enums;
using Backend.Infrastructure.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Backend.Api.BackGround;

public class SyncPlatformService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SyncPlatformService> _logger;
    private readonly TimeSpan _interval = TimeSpan.FromHours(1);

    internal SyncPlatformService(IServiceScopeFactory scopeFactory, ILogger<SyncPlatformService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }
    
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("SyncPlatformService started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunSyncAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation("SyncPlatformService stopping");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Critical error in SyncPlatformService");
            }

            await Task.Delay(_interval, stoppingToken);
        }
    }
    
    private async Task RunSyncAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var cutoffDate = DateTime.UtcNow.AddDays(-7);
        
        //TODO: Поправить сбор студентов
        var activeUsers = await db.Users
            .Where(u => u.LastActivityDate >= cutoffDate)
            .Where(u => u.Status == UserStatusType.Student)
            .ToListAsync(ct);

        _logger.LogInformation("Found {Count} active users for synchronization", activeUsers.Count);

        foreach (var user in activeUsers)
        {
            if (ct.IsCancellationRequested)
                break;

            try
            {
                await mediator.Send(new SyncUserSolutionsCommand(user.Id, PlatformType.Timus), ct);
                await mediator.Send(new SyncUserSolutionsCommand(user.Id, PlatformType.Acmp), ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during user synchronization {UserId}", user.Id);
            }
        }
    }
}