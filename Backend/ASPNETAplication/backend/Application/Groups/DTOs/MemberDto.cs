namespace Backend.Application.Groups.DTOs;

internal sealed record MemberDto(
    int Id,
    string Name,
    string Role
);