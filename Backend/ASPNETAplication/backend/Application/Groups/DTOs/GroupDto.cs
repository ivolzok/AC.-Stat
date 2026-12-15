namespace Backend.Application.Groups.DTOs;

internal sealed record GroupDto(
    int Id,
    string Name,
    string Description,
    string Role,
    int UserCount
);