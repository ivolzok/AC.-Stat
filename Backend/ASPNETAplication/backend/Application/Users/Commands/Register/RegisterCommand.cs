using MediatR;

namespace Backend.Application.Users.Commands.Register;

internal sealed record RegisterCommand(
    string Email,
    string Password
    ) : IRequest;