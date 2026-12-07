namespace Backend.Application.Users.DTOs;

internal sealed record UserDto(
    int Id,
    string? Name,
    string? Organization,
    string Status
);