using Backend.Application.Exceptions;
using Backend.Application.Groups.DTOs;
using Backend.Application.Interfaces.Repositories.Groups;
using MediatR;

namespace Backend.Application.Groups.Queries.GetGroupResults;

internal sealed class GetGroupResultsHandler : IRequestHandler<GetGroupResultsQuery, GroupResultsDto>
{
    private readonly IGroupRepository _groupRepository;
    private readonly IGroupMemberRepository _memberRepository;

    public GetGroupResultsHandler(IGroupRepository groupRepository, IGroupMemberRepository memberRepository)
    {
        _groupRepository = groupRepository;
        _memberRepository = memberRepository;
    }

    public async Task<GroupResultsDto> Handle(GetGroupResultsQuery request, CancellationToken ct)
    {
        var groupExists = await _groupRepository.ExistsAsync(request.GroupId, ct);
        if (!groupExists)
            throw new RequestException(RequestError.NotFound, "Группа не найдена");

        var memberExists = await _memberRepository.ExistsAsync(request.UserId, request.GroupId, ct);
        if (!memberExists)
            throw new RequestException(RequestError.Forbidden, "Нет доступа к этой группе");

        var nowUtc = DateTime.UtcNow;

        return await _groupRepository.GetGroupResultsAsync(request.GroupId, nowUtc, ct);
    }
}
