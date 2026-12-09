using MediatR;

namespace Backend.Application.Groups.Commands.DeleteGroup;

internal sealed record DeleteGroupCommand(
    int UserId,
    int GroupId
    ) : IRequest;