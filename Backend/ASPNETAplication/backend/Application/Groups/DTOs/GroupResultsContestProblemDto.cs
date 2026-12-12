using Backend.Application.Problems.DTOs;

namespace Backend.Application.Groups.DTOs;

internal sealed record GroupResultsContestProblemDto(
    int Id,
    string Letter,
    ProblemSummaryDto Problem,
    int Points
);
