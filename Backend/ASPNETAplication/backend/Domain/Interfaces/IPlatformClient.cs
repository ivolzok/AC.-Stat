using Backend.Domain.Dto;

namespace Backend.Domain.Interfaces;

internal interface IPlatformClient
{
    Task<IReadOnlyList<SubmissionDto>> GetSubmissionsAsync(
        string accountUrl, 
        int lastCheckedSubmissionId,
        CancellationToken ct);
}