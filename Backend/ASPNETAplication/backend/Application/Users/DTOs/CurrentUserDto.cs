namespace Backend.Application.Users.DTOs;

internal sealed record CurrentUserDto(
    int Id,
    string Email,
    string? Name,
    string? Organization,
    string Status
);