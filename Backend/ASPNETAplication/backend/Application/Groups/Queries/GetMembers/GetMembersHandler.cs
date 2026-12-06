using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Groups;
using MediatR;

namespace Backend.Application.Groups.Queries.GetMembers;

internal sealed class GetMembersHandler : IRequestHandler<GetMembersQuery, GetMembersResponse>
{
    private readonly IGroupRepository _groupRepository;
    private readonly IGroupMemberRepository _memberRepository;

    public GetMembersHandler(IGroupRepository groupRepository, IGroupMemberRepository memberRepository)
    {
        _groupRepository = groupRepository;
        _memberRepository = memberRepository;
    }

    public async Task<GetMembersResponse> Handle(GetMembersQuery request, CancellationToken ct)
    {
        var groupExists = await _groupRepository.ExistsAsync(request.GroupId, ct);

        if (!groupExists)
            throw new RequestException(RequestError.NotFound, "Группа не найдена");

        var memberExists = await _memberRepository.ExistsAsync(request.UserId, request.GroupId, ct);

        if (!memberExists)
            throw new RequestException(RequestError.Forbidden, "Нет доступа к этой группе");

        var members = await _memberRepository.GetMembersAsync(request.GroupId, ct);

        return new GetMembersResponse(members);
    }
}