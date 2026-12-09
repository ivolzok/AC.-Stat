namespace Backend.Application.Problems.DTOs;

internal sealed record MyProblemDetailsDto(
    int Id,
    SystemProblemDto Problem,
    int Rate,
    IReadOnlyList<string> Tags
);
