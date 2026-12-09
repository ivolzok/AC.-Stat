using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Problems;
using Backend.Application.Interfaces.Repositories.Users;
using MediatR;

namespace Backend.Application.Problems.Commands.DeleteMyProblem;

internal sealed class DeleteMyProblemHandler : IRequestHandler<DeleteMyProblemCommand>
{
    private readonly IUserRepository _userRepository;
    private readonly IMyProblemRepository _myProblemRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteMyProblemHandler(
        IUserRepository userRepository,
        IMyProblemRepository myProblemRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _myProblemRepository = myProblemRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteMyProblemCommand request, CancellationToken ct)
    {
        var isTeacher = await _userRepository.IsTeacherAsync(request.UserId, ct);
        if (!isTeacher)
            throw new RequestException(RequestError.Forbidden, "Недостаточно прав для доступа к задачам");

        var myProblem = await _myProblemRepository.GetByIdAsync(request.UserId, request.MyProblemId, ct);
        if (myProblem is null)
            throw new RequestException(RequestError.NotFound, "Задача не найдена в вашем архиве");

        _myProblemRepository.Remove(myProblem);

        await _unitOfWork.SaveChangesAsync(ct);
    }
}
