using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Users.DTOs;
using MediatR;

namespace Backend.Application.Users.Queries.GetMe;

internal sealed class GetMeHandler : IRequestHandler<GetMeQuery, CurrentUserDto>
{
    private readonly IUserRepository _userRepository;

    public GetMeHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<CurrentUserDto> Handle(GetMeQuery request, CancellationToken ct)
    {
        var user = await _userRepository.GetByIdAsync(request.CurrentUserId, ct);

        if (user is null)
            throw new RequestException(RequestError.Unauthorized, "Требуется авторизация");

        return new CurrentUserDto(
            user.Id,
            user.Email,
            user.Name,
            user.Organization,
            user.Status.ToString().ToLowerInvariant());
    }
}