using MediatR;

namespace Backend.Application.Groups.Commands.UpdateGroup;

internal sealed record UpdateGroupCommand(
    int UserId,
    int GroupId,
    string Name,
    string Description
    ) : IRequest;