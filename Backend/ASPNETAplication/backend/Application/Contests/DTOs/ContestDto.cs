namespace Backend.Application.Contests.DTOs;

internal sealed record ContestDto(
    int Id,
    string Name,
    string Description,
    int ProblemsCount,
    DateTime StartsAt,
    DateTime EndsAt
);
