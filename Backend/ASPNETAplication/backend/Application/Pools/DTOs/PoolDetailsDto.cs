using Backend.Application.Problems.DTOs;

namespace Backend.Application.Pools.DTOs;

internal sealed record PoolDetailsDto(
    int Id,
    string Name,
    string Description,
    IReadOnlyList<string> Tags,
    IReadOnlyList<MyProblemDto> MyProblems
);
