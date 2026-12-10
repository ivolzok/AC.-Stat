namespace Backend.Application.Groups.DTOs;

internal sealed record GroupResultsSummaryDto(
    int StudentsCount,
    int ContestsCount,
    int ProblemsCount
);
