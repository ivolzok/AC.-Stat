using Backend.Domain.Enums;

namespace Backend.Application.Interfaces.Services;

internal interface IProblemRateService
{
    int CalculateRate(
        PlatformType platform,
        int difficulty);
}
