namespace Backend.Application.Contests.DTOs;

internal sealed record ContestDetailsDto(
    int Id,
    string Name,
    string Description,
    DateTime StartsAt,
    DateTime EndsAt,
    int ProblemsCount,
    IReadOnlyList<ContestProblemDto> Problems
);
