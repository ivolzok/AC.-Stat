namespace Backend.Application.Groups.DTOs;

internal sealed record InvitationGroupDto(
    int Id,
    string Name,
    string Description,
    int UserCount
);