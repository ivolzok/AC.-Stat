namespace Backend.Application.Problems.DTOs;

internal sealed record ProblemSummaryDto(
    int Id,
    string Name,
    string Site
);
