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
    private readonly IContestRepository _contestRepository;
    private readonly IContestProblemRepository _contestProblemRepository;

    public GetContestProblemHandler(
        IGroupRepository groupRepository,
        IGroupMemberRepository memberRepository,
        IContestRepository contestRepository,
        IContestProblemRepository contestProblemRepository)
    {
        _groupRepository = groupRepository;
        _memberRepository = memberRepository;
        _contestRepository = contestRepository;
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

        var contest = await _contestRepository.GetByIdAsync(request.GroupId, request.ContestId, ct);
        if (contest is null)
            throw new RequestException(RequestError.NotFound, "Контест не найден");

        if (member.Role != GroupRoleType.Manager && DateTime.UtcNow < contest.StartsAt)
            throw new RequestException(RequestError.Forbidden, "Контест ещё не начался");

        var problem = await _contestProblemRepository.GetProblemDetailsAsync(
            contest.Id, request.ContestProblemId, ct);
        
        if (problem is null)
            throw new RequestException(RequestError.NotFound, "Задача не найдена в контесте");

        return problem;
    }
}
