using MediatR;

namespace Backend.Application.Users.Commands.ConfirmRegistration;

internal sealed record ConfirmRegistrationCommand(
    string Email,
    string Password,
    int Code
    ) : IRequest;