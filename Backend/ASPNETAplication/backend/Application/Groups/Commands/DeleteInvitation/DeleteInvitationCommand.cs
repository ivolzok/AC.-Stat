using MediatR;

namespace Backend.Application.Groups.Commands.DeleteInvitation;

internal sealed record DeleteInvitationCommand(
    int UserId,
    int GroupId,
    int InviteId
    ) : IRequest;