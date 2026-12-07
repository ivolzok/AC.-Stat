using MediatR;

namespace Backend.Application.Users.Commands.UpdateProfile;

internal sealed record UpdateProfileCommand(
    int CurrentUserId,
    string Name,
    string Organization,
    string Status
    ) : IRequest;