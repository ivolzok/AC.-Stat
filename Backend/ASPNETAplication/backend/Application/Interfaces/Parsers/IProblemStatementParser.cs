using Backend.Application.ServicesDTOs;

namespace Backend.Application.Interfaces.Parsers;

public interface IProblemStatementParser
{
    Task<ProblemDto> Parse(string problemUrl, CancellationToken ct);
}
