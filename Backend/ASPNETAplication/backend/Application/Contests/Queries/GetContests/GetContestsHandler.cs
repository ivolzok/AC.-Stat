using Backend.Application.Contests.DTOs;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Contests;
using Backend.Application.Interfaces.Repositories.Groups;
using MediatR;

namespace Backend.Application.Contests.Queries.GetContests;

internal sealed class GetContestsHandler : IRequestHandler<GetContestsQuery, IReadOnlyList<ContestDto>>
{
    private readonly IGroupRepository _groupRepository;
    private readonly IGroupMemberRepository _memberRepository;
    private readonly IContestRepository _contestRepository;

    public GetContestsHandler(
        IGroupRepository groupRepository,
        IGroupMemberRepository memberRepository,
        IContestRepository contestRepository)
    {
        _groupRepository = groupRepository;
        _memberRepository = memberRepository;
        _contestRepository = contestRepository;
    }

    public async Task<IReadOnlyList<ContestDto>> Handle(GetContestsQuery request, CancellationToken ct)
    {
        var groupExists = await _groupRepository.ExistsAsync(request.GroupId, ct);

        if (!groupExists)
            throw new RequestException(RequestError.NotFound, "Группа не найдена");

        var memberExists = await _memberRepository.ExistsAsync(request.UserId, request.GroupId, ct);

        if (!memberExists)
            throw new RequestException(RequestError.Forbidden, "Нет доступа к этой группе");

        return await _contestRepository.GetGroupContestsAsync(request.GroupId, ct);
    }
}
