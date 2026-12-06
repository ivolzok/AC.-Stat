using MediatR;

namespace Backend.Application.Groups.Queries.ResolveInvitation;

internal sealed record ResolveInvitationQuery(
    int UserId,
    string Link
    ) : IRequest<ResolveInvitationResponse>;