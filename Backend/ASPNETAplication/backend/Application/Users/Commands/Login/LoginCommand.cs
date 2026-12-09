using MediatR;

namespace Backend.Application.Users.Commands.Login;

internal sealed record LoginCommand(
    string Email,
    string Password
    ) : IRequest<LoginResponse>;