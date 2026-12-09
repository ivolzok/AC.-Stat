namespace Backend.Application.Contests.DTOs;

internal sealed record ContestProblemDto(
    int Id,
    string Letter,
    ContestProblemInfoDto Problem,
    int Rate,
    IReadOnlyList<string> Tags,
    int Points
);
