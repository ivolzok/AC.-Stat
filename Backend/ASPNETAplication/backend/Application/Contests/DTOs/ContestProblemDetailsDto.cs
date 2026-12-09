namespace Backend.Application.Contests.DTOs;

internal sealed record ContestProblemDetailsDto(
    int Id,
    string Letter,
    ContestProblemStatementDto Problem,
    int Rate,
    IReadOnlyList<string> Tags,
    int Points
);
