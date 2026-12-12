using Backend.Application.Contests.DTOs;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Contests;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Domain.Enums;
using MediatR;

namespace Backend.Application.Contests.Queries.GetContest;

internal sealed class GetContestHandler : IRequestHandler<GetContestQuery, ContestDetailsDto>
{
    private readonly IGroupRepository _groupRepository;
    private readonly IGroupMemberRepository _memberRepository;
    private readonly IContestRepository _contestRepository;

    public GetContestHandler(
        IGroupRepository groupRepository,
        IGroupMemberRepository memberRepository,
        IContestRepository contestRepository)
    {
        _groupRepository = groupRepository;
        _memberRepository = memberRepository;
        _contestRepository = contestRepository;
    }

    public async Task<ContestDetailsDto> Handle(GetContestQuery request, CancellationToken ct)
    {
        var groupExists = await _groupRepository.ExistsAsync(request.GroupId, ct);
        if (!groupExists)
            throw new RequestException(RequestError.NotFound, "Группа не найдена");

        var member = await _memberRepository.GetAsync(request.UserId, request.GroupId, ct);
        if (member is null)
            throw new RequestException(RequestError.Forbidden, "Нет доступа к этой группе");

        var contest = await _contestRepository.GetContestDetailsAsync(
            request.GroupId, request.ContestId, member.Role == GroupRoleType.Manager, DateTime.UtcNow, ct);
        if (contest is null)
            throw new RequestException(RequestError.NotFound, "Контест не найден");

        return contest;
    }
}