using Backend.Domain.Entities;
using Backend.Domain.Interfaces;
using Backend.Infrastructure.Data;
using MediatR;

namespace Backend.Application.SyncUserSolutions;

internal class SyncUserSolutionsHandler : IRequestHandler<SyncUserSolutionsCommand>
{
    private readonly AppDbContext _db;
    private readonly IPlatformClientFactory _clientFactory;

    internal SyncUserSolutionsHandler(AppDbContext db, IPlatformClientFactory clientFactory)
    {
        _db = db;
        _clientFactory = clientFactory;
    }
    
    public async Task Handle(SyncUserSolutionsCommand request, CancellationToken ct)
    {
        var user = await _db.Users.FindAsync(new object[] { request.UserId }, ct);
        if (user == null) return;

        var client = _clientFactory.GetPlatformClient(request.Platform);

        var syncState = await _db.PlatformSyncStates
            .FirstOrDefaultAsync(s => s.UserId == request.UserId && s.Platform == request.Platform, ct);

        int fromId = syncState?.LastSyncedSubmissionId ?? 0;

        var submissions = await client.GetSubmissionsAsync(user.AccountUrl, fromId, ct);

        if (!submissions.Any()) return;

        foreach (var submission in submissions)
        {
            var existing = await _db.Solutions
                .FirstOrDefaultAsync(s => s.PlatformProblemId == submission.ProblemId
                                          && s.Platform == request.Platform
                                          && s.UserId == request.UserId, ct);

            if (existing == null)
            {
                _db.Solutions.Add(new Solution(
                    lastSolutionId: submission.Id,
                    platform: request.Platform,
                    platformProblemId: submission.ProblemId,
                    status: submission.Status,
                    attempts: 1,
                    firstSuccessDate: submission.IsAccepted ? submission.Date : null));
            }
            else
            {
                existing.UpdateLastSolutionId(submission.Id);
                // TODO: обновление статуса, попыток
            }
        }

        var maxId = submissions.Max(s => s.Id);

        if (syncState == null)
        {
            syncState = new PlatformSyncState(request.UserId, request.Platform, maxId);
            _db.PlatformSyncStates.Add(syncState);
        }
        else
        {
            syncState.UpdateCursor(maxId);
        }

        await _db.SaveChangesAsync(ct);
    }
}