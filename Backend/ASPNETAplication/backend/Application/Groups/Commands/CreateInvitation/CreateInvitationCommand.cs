using MediatR;

namespace Backend.Application.Groups.Commands.CreateInvitation;

internal sealed record CreateInvitationCommand(
    int UserId,
    int GroupId,
    int MaxUses,
    string Role
    ) : IRequest;