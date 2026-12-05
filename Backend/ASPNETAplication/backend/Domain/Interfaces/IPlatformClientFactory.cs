using Backend.Domain.Enums;

namespace Backend.Domain.Interfaces;

internal interface IPlatformClientFactory
{
    IPlatformClient GetPlatformClient(PlatformType platformType);
}