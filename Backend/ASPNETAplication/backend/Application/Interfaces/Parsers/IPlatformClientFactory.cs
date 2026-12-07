using Backend.Domain.Enums;

namespace Backend.Application.Interfaces.Parsers;

internal interface IPlatformClientFactory
{
    IPlatformClient GetPlatformClient(PlatformType platformType);
}