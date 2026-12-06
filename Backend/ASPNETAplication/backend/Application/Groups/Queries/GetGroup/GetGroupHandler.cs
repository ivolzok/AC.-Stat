using Backend.Application.Exceptions;
using Backend.Application.Groups.DTOs;
using Backend.Application.Interfaces.Repositories.Groups;
using MediatR;

namespace Backend.Application.Groups.Queries.GetGroup;

internal sealed class GetGroupHandler : IRequestHandler<GetGroupQuery, GroupDto>
{
    private readonly IGroupRepository _groupRepository;
    private readonly IGroupMemberRepository _memberRepository;

    public GetGroupHandler(IGroupRepository groupRepository, IGroupMemberRepository memberRepository)
    {
        _groupRepository = groupRepository;
        _memberRepository = memberRepository;
    }

    public async Task<GroupDto> Handle(GetGroupQuery request, CancellationToken ct)
    {
        var group = await _groupRepository.GetByIdAsync(request.GroupId, ct);

        if (group is null)
            throw new RequestException(RequestError.NotFound, "Группа не найдена");

        var member = await _memberRepository.GetAsync(request.UserId, request.GroupId, ct);

        if (member is null)
            throw new RequestException(RequestError.Forbidden, "Нет доступа к этой группе");

        var userCount = await _memberRepository.CountByGroupIdAsync(request.GroupId, ct);

        return new GroupDto(
            group.Id,
            group.Name,
            group.Description,
            member.Role.ToString().ToLowerInvariant(),
            userCount);
    }
}