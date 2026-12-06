using MediatR;

namespace Backend.Application.Groups.Queries.GetInvitations;

internal sealed record GetInvitationsQuery(
    int UserId,
    int GroupId
    ) : IRequest<GetInvitationsResponse>;