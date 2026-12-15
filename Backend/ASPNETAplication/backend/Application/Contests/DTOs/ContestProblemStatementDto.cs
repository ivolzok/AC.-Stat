namespace Backend.Application.Contests.DTOs;

internal sealed record ContestProblemStatementDto(
    int Id,
    string Name,
    string Link,
    string Site,
    string Statement
);
