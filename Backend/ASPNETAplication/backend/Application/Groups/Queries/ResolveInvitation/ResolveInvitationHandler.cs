using MediatR;

namespace Backend.Application.Groups.Queries.ResolveInvitation;

internal sealed class ResolveInvitationHandler : IRequestHandler<ResolveInvitationQuery, ResolveInvitationResponse>
{
    public Task<ResolveInvitationResponse> Handle(ResolveInvitationQuery request, CancellationToken ct)
    {
        throw new NotImplementedException();
    }
}