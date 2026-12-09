using Backend.Application.Groups.DTOs;

namespace Backend.Application.Groups.Queries.ResolveInvitation;

internal sealed record ResolveInvitationResponse(
    string Role,
    InvitationGroupDto Group
);