using Backend.Application.Contests.DTOs;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Contests;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Domain.Enums;
using MediatR;

namespace Backend.Application.Contests.Queries.GetContestProblem;

internal sealed class GetContestProblemHandler : IRequestHandler<GetContestProblemQuery, ContestProblemDetailsDto>
{
    private readonly IGroupRepository _groupRepository;
    private readonly IGroupMemberRepository _memberRepository;
    private readonly IContestProblemRepository _contestProblemRepository;

    public GetContestProblemHandler(
        IGroupRepository groupRepository,
        IGroupMemberRepository memberRepository,
        IContestProblemRepository contestProblemRepository)
    {
        _groupRepository = groupRepository;
        _memberRepository = memberRepository;
        _contestProblemRepository = contestProblemRepository;
    }

    public async Task<ContestProblemDetailsDto> Handle(GetContestProblemQuery request, CancellationToken ct)
    {
        var groupExists = await _groupRepository.ExistsAsync(request.GroupId, ct);
        if (!groupExists)
            throw new RequestException(RequestError.NotFound, "Группа не найдена");

        var member = await _memberRepository.GetAsync(request.UserId, request.GroupId, ct);
        if (member is null)
            throw new RequestException(RequestError.Forbidden, "Нет доступа к этой группе");

        var result = await _contestProblemRepository.GetProblemDetailsAsync(
            request.GroupId, request.ContestId, request.ContestProblemId,
            member.Role == GroupRoleType.Manager, DateTime.UtcNow, ct);
        if (result is null)
            throw new RequestException(RequestError.NotFound, "Контест не найден");

        var (canViewProblems, problem) = result.Value;
        if (!canViewProblems)
            throw new RequestException(RequestError.Forbidden, "Контест ещё не начался");

        if (problem is null)
            throw new RequestException(RequestError.NotFound, "Задача не найдена в контесте");

        return problem;
    }
}