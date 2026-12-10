namespace Backend.Application.Groups.DTOs;

internal sealed record GroupResultsStudentResultDto(
    int ContestId,
    int ContestProblemId,
    string Status,
    int Attempts,
    bool SolvedAtContest
);
