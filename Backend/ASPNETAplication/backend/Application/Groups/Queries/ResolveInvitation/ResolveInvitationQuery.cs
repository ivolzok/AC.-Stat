using MediatR;

namespace Backend.Application.Groups.Queries.ResolveInvitation;

internal sealed record ResolveInvitationQuery(
    string Link
    ) : IRequest<ResolveInvitationResponse>;