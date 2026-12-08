using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Pools;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Pools.DTOs;
using MediatR;

namespace Backend.Application.Pools.Queries.GetPools;

internal sealed class GetPoolsHandler : IRequestHandler<GetPoolsQuery, IReadOnlyList<PoolDto>>
{
    private readonly IUserRepository _userRepository;
    private readonly IPoolRepository _poolRepository;

    public GetPoolsHandler(IUserRepository userRepository, IPoolRepository poolRepository)
    {
        _userRepository = userRepository;
        _poolRepository = poolRepository;
    }

    public async Task<IReadOnlyList<PoolDto>> Handle(GetPoolsQuery request, CancellationToken ct)
    {
        var isTeacher = await _userRepository.IsTeacherAsync(request.UserId, ct);

        if (!isTeacher)
            throw new RequestException(RequestError.Forbidden, "Недостаточно прав для доступа к пуллам");

        return await _poolRepository.GetUserPoolsAsync(request.UserId, ct);
    }
}
