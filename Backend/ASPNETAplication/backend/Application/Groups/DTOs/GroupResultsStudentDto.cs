namespace Backend.Application.Groups.DTOs;

internal sealed record GroupResultsStudentDto(
    int Id,
    string Name,
    IReadOnlyList<GroupResultsStudentResultDto> Results
);
