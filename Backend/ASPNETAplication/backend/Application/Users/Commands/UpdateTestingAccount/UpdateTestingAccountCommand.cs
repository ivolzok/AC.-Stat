using MediatR;

namespace Backend.Application.Users.Commands.UpdateTestingAccount;

internal sealed record UpdateTestingAccountCommand(
    int CurrentUserId,
    string Platform,
    string Link
    ) : IRequest;