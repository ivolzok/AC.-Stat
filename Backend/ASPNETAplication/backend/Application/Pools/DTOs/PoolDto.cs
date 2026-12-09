namespace Backend.Application.Pools.DTOs;

internal sealed record PoolDto(
    int Id,
    string Name,
    string Description,
    IReadOnlyList<string> Tags,
    int TasksCount
);
