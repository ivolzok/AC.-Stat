using Backend.Application.Interfaces.Parsers;
using Backend.Domain.Enums;

namespace Backend.Infrastructure.ExternalServices;

internal class PlatformClientFactory : IPlatformClientFactory
{
    private readonly IKeyedServiceProvider _keyedServiceProvider;

    internal PlatformClientFactory(IKeyedServiceProvider keyedServiceProvider)
    {
        _keyedServiceProvider = keyedServiceProvider;
    }

    public IPlatformClient GetPlatformClient(PlatformType platform)
    {
        return _keyedServiceProvider.GetRequiredKeyedService<IPlatformClient>(platform.ToString());
    }
}