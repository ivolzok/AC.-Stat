using MediatR;

namespace Backend.Application.Groups.Commands.UpdateMemberRole;

internal sealed record UpdateMemberRoleCommand(
    int UserId,
    int GroupId,
    int MemberId,
    string Role
    ) : IRequest;