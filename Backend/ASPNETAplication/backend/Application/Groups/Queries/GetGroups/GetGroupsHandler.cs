using Backend.Application.Interfaces.Repositories.Groups;
using MediatR;

namespace Backend.Application.Groups.Queries.GetGroups;

internal sealed class GetGroupsHandler : IRequestHandler<GetGroupsQuery, GetGroupsResponse>
{
    private readonly IGroupRepository _groupRepository;

    public GetGroupsHandler(IGroupRepository groupRepository)
    {
        _groupRepository = groupRepository;
    }

    public async Task<GetGroupsResponse> Handle(GetGroupsQuery request, CancellationToken ct)
    {
        var groups = await _groupRepository.GetUserGroupsAsync(request.UserId, ct);

        return new GetGroupsResponse(groups);
    }
}