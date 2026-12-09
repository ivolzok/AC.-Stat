using MediatR;

namespace Backend.Application.Users.Commands.SendConfirmationCode;

internal sealed record SendConfirmationCodeCommand(
    string Email
    ) : IRequest;