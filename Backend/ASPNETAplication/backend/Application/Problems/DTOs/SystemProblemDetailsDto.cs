namespace Backend.Application.Problems.DTOs;

internal sealed record SystemProblemDetailsDto(
    int Id,
    string Name,
    string Link,
    string Site,
    int Rate,
    IReadOnlyList<string> Tags,
    string Statement,
    bool IsForked
);
