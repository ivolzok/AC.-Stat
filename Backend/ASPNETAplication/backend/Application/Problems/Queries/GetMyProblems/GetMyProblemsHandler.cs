using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Problems;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Problems.DTOs;
using MediatR;

namespace Backend.Application.Problems.Queries.GetMyProblems;

internal sealed class GetMyProblemsHandler : IRequestHandler<GetMyProblemsQuery, IReadOnlyList<MyProblemDto>>
{
    private readonly IUserRepository _userRepository;
    private readonly IMyProblemRepository _myProblemRepository;

    public GetMyProblemsHandler(IUserRepository userRepository, IMyProblemRepository myProblemRepository)
    {
        _userRepository = userRepository;
        _myProblemRepository = myProblemRepository;
    }

    public async Task<IReadOnlyList<MyProblemDto>> Handle(GetMyProblemsQuery request, CancellationToken ct)
    {
        var isTeacher = await _userRepository.IsTeacherAsync(request.UserId, ct);

        if (!isTeacher)
            throw new RequestException(RequestError.Forbidden, "Недостаточно прав для доступа к задачам");

        return await _myProblemRepository.GetMyProblemsAsync(request.UserId, ct);
    }
}
