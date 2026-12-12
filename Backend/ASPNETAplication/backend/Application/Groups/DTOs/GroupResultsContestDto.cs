namespace Backend.Application.Groups.DTOs;

internal sealed record GroupResultsContestDto(
    int Id,
    string Name,
    IReadOnlyList<GroupResultsContestProblemDto> Problems
);
