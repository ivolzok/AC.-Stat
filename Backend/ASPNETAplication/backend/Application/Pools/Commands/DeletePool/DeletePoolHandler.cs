using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Pools;
using Backend.Application.Interfaces.Repositories.Users;
using MediatR;

namespace Backend.Application.Pools.Commands.DeletePool;

internal sealed class DeletePoolHandler : IRequestHandler<DeletePoolCommand>
{
    private readonly IUserRepository _userRepository;
    private readonly IPoolRepository _poolRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeletePoolHandler(
        IUserRepository userRepository,
        IPoolRepository poolRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _poolRepository = poolRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeletePoolCommand request, CancellationToken ct)
    {
        var isTeacher = await _userRepository.IsTeacherAsync(request.UserId, ct);

        if (!isTeacher)
            throw new RequestException(RequestError.Forbidden, "Недостаточно прав для доступа к пуллам");

        var pool = await _poolRepository.GetByIdAsync(request.UserId, request.PoolId, ct);

        if (pool is null)
            throw new RequestException(RequestError.NotFound, "Пулл не найден в ваших пуллах");

        _poolRepository.Remove(pool);

        await _unitOfWork.SaveChangesAsync(ct);
    }
}
