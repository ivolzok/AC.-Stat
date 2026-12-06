using MediatR;

namespace Backend.Application.Groups.Queries.GetInvitations;

internal sealed class GetInvitationsHandler : IRequestHandler<GetInvitationsQuery, GetInvitationsResponse>
{
    public Task<GetInvitationsResponse> Handle(GetInvitationsQuery request, CancellationToken ct)
    {
        throw new NotImplementedException();
    }
}