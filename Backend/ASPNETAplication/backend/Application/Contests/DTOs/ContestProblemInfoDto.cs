namespace Backend.Application.Contests.DTOs;

internal sealed record ContestProblemInfoDto(
    int Id,
    string Name,
    string Link,
    string Site
);
