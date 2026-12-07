using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Problems;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Problems.DTOs;
using MediatR;

namespace Backend.Application.Problems.Queries.GetMyProblem;

internal sealed class GetMyProblemHandler : IRequestHandler<GetMyProblemQuery, MyProblemDetailsDto>
{
    private readonly IUserRepository _userRepository;
    private readonly IMyProblemRepository _myProblemRepository;

    public GetMyProblemHandler(IUserRepository userRepository, IMyProblemRepository myProblemRepository)
    {
        _userRepository = userRepository;
        _myProblemRepository = myProblemRepository;
    }

    public async Task<MyProblemDetailsDto> Handle(GetMyProblemQuery request, CancellationToken ct)
    {
        var isTeacher = await _userRepository.IsTeacherAsync(request.UserId, ct);

        if (!isTeacher)
            throw new RequestException(RequestError.Forbidden, "Недостаточно прав для доступа к задачам");

        var problem = await _myProblemRepository.GetMyProblemDetailsAsync(request.UserId, request.MyProblemId, ct);

        if (problem is null)
            throw new RequestException(RequestError.NotFound, "Задача не найдена в вашем архиве");

        return problem;
    }
}
