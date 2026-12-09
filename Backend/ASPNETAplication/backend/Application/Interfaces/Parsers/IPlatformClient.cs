using Backend.Application.ServicesDTOs;

namespace Backend.Application.Interfaces.Parsers;

internal interface IPlatformClient
{
    Task<IReadOnlyList<SubmissionDto>> GetSubmissionsAsync(
        string accountUrl, 
        int lastCheckedSubmissionId,
        CancellationToken ct);
}