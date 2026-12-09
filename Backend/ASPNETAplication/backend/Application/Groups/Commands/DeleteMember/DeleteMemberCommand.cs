using MediatR;

namespace Backend.Application.Groups.Commands.DeleteMember;

internal sealed record DeleteMemberCommand(
    int UserId,
    int GroupId,
    int MemberId
    ) : IRequest;