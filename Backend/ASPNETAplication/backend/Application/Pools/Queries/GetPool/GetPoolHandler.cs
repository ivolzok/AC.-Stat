using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Pools;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Pools.DTOs;
using MediatR;

namespace Backend.Application.Pools.Queries.GetPool;

internal sealed class GetPoolHandler : IRequestHandler<GetPoolQuery, PoolDetailsDto>
{
    private readonly IUserRepository _userRepository;
    private readonly IPoolRepository _poolRepository;

    public GetPoolHandler(IUserRepository userRepository, IPoolRepository poolRepository)
    {
        _userRepository = userRepository;
        _poolRepository = poolRepository;
    }

    public async Task<PoolDetailsDto> Handle(GetPoolQuery request, CancellationToken ct)
    {
        var isTeacher = await _userRepository.IsTeacherAsync(request.UserId, ct);

        if (!isTeacher)
            throw new RequestException(RequestError.Forbidden, "Недостаточно прав для доступа к пуллам");

        var pool = await _poolRepository.GetPoolDetailsAsync(request.UserId, request.PoolId, ct);

        if (pool is null)
            throw new RequestException(RequestError.NotFound, "Пулл не найден в ваших пуллах");

        return pool;
    }
}
