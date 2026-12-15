using Backend.Domain.Enums;

namespace Backend.Application.Interfaces.Services;

internal interface IProblemLinkService
{
    bool TryParse(
        string? link,
        out PlatformType platform,
        out int platformProblemId);
}
