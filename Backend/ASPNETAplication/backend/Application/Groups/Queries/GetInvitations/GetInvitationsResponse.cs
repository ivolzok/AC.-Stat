using Backend.Application.Groups.DTOs;

namespace Backend.Application.Groups.Queries.GetInvitations;

internal sealed record GetInvitationsResponse(
    IReadOnlyList<InvitationDto> Invites
);