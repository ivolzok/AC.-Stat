using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Users.DTOs;
using MediatR;

namespace Backend.Application.Users.Queries.GetUser;

internal sealed class GetUserHandler : IRequestHandler<GetUserQuery, UserDto>
{
    private readonly IUserRepository _userRepository;

    public GetUserHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<UserDto> Handle(GetUserQuery request, CancellationToken ct)
    {
        var user = await _userRepository.GetByIdAsync(request.UserId, ct);

        if (user is null)
            throw new RequestException(RequestError.NotFound, "Пользователь не найден");

        return new UserDto(
            user.Id,
            user.Name,
            user.Organization,
            user.Status.ToString().ToLowerInvariant());
    }
}