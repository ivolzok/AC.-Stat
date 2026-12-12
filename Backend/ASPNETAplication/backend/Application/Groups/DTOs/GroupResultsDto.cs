namespace Backend.Application.Groups.DTOs;

internal sealed record GroupResultsDto(
    GroupResultsSummaryDto Summary,
    IReadOnlyList<GroupResultsContestDto> Contests,
    IReadOnlyList<GroupResultsStudentDto> Students
);
