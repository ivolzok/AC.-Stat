using Backend.Application.Groups.DTOs;
using Backend.Application.Interfaces.Repositories.Groups;
using MediatR;

namespace Backend.Application.Groups.Queries.GetGroups;

internal sealed class GetGroupsHandler : IRequestHandler<GetGroupsQuery, IReadOnlyList<GroupDto>>
{
    private readonly IGroupRepository _groupRepository;

    public GetGroupsHandler(IGroupRepository groupRepository)
    {
        _groupRepository = groupRepository;
    }

    public async Task<IReadOnlyList<GroupDto>> Handle(GetGroupsQuery request, CancellationToken ct)
    {
        var groups = await _groupRepository.GetUserGroupsAsync(request.UserId, ct);

        return groups;
    }
}