namespace Backend.Application.Groups.DTOs;

internal sealed record InvitationDto(
    int Id,
    string Link,
    int MaxUses,
    string Role
);