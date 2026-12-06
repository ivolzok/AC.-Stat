using MediatR;

namespace Backend.Application.Groups.Commands.JoinGroup;

internal sealed record JoinGroupCommand(
    int UserId,
    string Link
    ) : IRequest;