using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Problems;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Problems.DTOs;
using MediatR;

namespace Backend.Application.Problems.Queries.GetProblems;

internal sealed class GetProblemsHandler : IRequestHandler<GetProblemsQuery, IReadOnlyList<SystemProblemDto>>
{
    private readonly IUserRepository _userRepository;
    private readonly IProblemRepository _problemRepository;

    public GetProblemsHandler(IUserRepository userRepository, IProblemRepository problemRepository)
    {
        _userRepository = userRepository;
        _problemRepository = problemRepository;
    }

    public async Task<IReadOnlyList<SystemProblemDto>> Handle(GetProblemsQuery request, CancellationToken ct)
    {
        var isTeacher = await _userRepository.IsTeacherAsync(request.UserId, ct);

        if (!isTeacher)
            throw new RequestException(RequestError.Forbidden, "Недостаточно прав для доступа к задачам");

        return await _problemRepository.GetProblemsAsync(ct);
    }
}
