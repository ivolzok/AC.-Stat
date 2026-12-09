namespace Backend.Application.Problems.DTOs;

internal sealed record MyProblemDto(
    int Id,
    ProblemSummaryDto Problem,
    int Rate,
    IReadOnlyList<string> Tags
);
