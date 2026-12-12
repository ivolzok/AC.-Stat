using Backend.Application.Interfaces.Parsers;
using Backend.Domain.Enums;

namespace Backend.Infrastructure.ExternalServices;

internal sealed class ProblemStatementParserFactory : IProblemStatementParserFactory
{
    private readonly TimusProblemParser _timusParser;
    private readonly AcmpProblemParser _acmpParser;

    public ProblemStatementParserFactory(
        TimusProblemParser timusParser,
        AcmpProblemParser acmpParser)
    {
        _timusParser = timusParser;
        _acmpParser = acmpParser;
    }

    public IProblemStatementParser GetParser(PlatformType platform) => platform switch
    {
        PlatformType.Timus => _timusParser,
        PlatformType.Acmp => _acmpParser,
        _ => throw new ArgumentOutOfRangeException(nameof(platform))
    };
}
