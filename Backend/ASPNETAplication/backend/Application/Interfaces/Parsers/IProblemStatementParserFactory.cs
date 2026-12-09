using Backend.Domain.Enums;

namespace Backend.Application.Interfaces.Parsers;

internal interface IProblemStatementParserFactory
{
    IProblemStatementParser GetParser(PlatformType platform);
}
