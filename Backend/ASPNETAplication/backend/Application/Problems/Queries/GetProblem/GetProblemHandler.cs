using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Problems;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Problems.DTOs;
using MediatR;

namespace Backend.Application.Problems.Queries.GetProblem;

internal sealed class GetProblemHandler : IRequestHandler<GetProblemQuery, SystemProblemDetailsDto>
{
    private readonly IUserRepository _userRepository;
    private readonly IProblemRepository _problemRepository;

    public GetProblemHandler(IUserRepository userRepository, IProblemRepository problemRepository)
    {
        _userRepository = userRepository;
        _problemRepository = problemRepository;
    }

    public async Task<SystemProblemDetailsDto> Handle(GetProblemQuery request, CancellationToken ct)
    {
        var isTeacher = await _userRepository.IsTeacherAsync(request.UserId, ct);

        if (!isTeacher)
            throw new RequestException(RequestError.Forbidden, "Недостаточно прав для доступа к задачам");

        var problem = await _problemRepository.GetProblemDetailsAsync(request.UserId, request.ProblemId, ct);

        if (problem is null)
            throw new RequestException(RequestError.NotFound, "Задача не найдена");

        return problem;
    }
}
