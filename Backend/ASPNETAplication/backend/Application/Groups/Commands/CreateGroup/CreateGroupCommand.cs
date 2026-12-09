using MediatR;

namespace Backend.Application.Groups.Commands.CreateGroup;

internal sealed record CreateGroupCommand(
    int UserId, 
    string Name, 
    string Description
    ) : IRequest;