using Backend.Application.Contests.DTOs;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Contests;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Domain.Entities.Contests;
using Backend.Domain.Enums;
using MediatR;

namespace Backend.Application.Contests.Queries.GetContest;

internal sealed class GetContestHandler : IRequestHandler<GetContestQuery, ContestDetailsDto>
{
    private readonly IGroupRepository _groupRepository;
    private readonly IGroupMemberRepository _memberRepository;
    private readonly IContestRepository _contestRepository;
    private readonly IContestProblemRepository _contestProblemRepository;

    public GetContestHandler(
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

    public async Task<ContestDetailsDto> Handle(GetContestQuery request, CancellationToken ct)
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

        IReadOnlyList<ContestProblemDto> problems;
        var problemsCount = 0;

        if (member.Role == GroupRoleType.Manager || DateTime.UtcNow >= contest.StartsAt)
        {
            problems = await _contestProblemRepository.GetContestProblemsAsync(contest.Id, ct);
            problemsCount = problems.Count;
        }
        else
        {
            problems = Array.Empty<ContestProblemDto>();
            problemsCount = await _contestProblemRepository.CountByContestIdAsync(contest.Id, ct);
        }

        return new ContestDetailsDto(
            contest.Id,
            contest.Name,
            contest.Description,
            contest.StartsAt,
            contest.EndsAt,
            problemsCount,
            problems);
    }
}
