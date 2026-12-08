using Backend.Application.Exceptions;
using Backend.Application.Groups.DTOs;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Application.Interfaces.Services;
using MediatR;

namespace Backend.Application.Groups.Queries.ResolveInvitation;

internal sealed class ResolveInvitationHandler : IRequestHandler<ResolveInvitationQuery, ResolveInvitationResponse>
{
    private readonly IGroupRepository _groupRepository;
    private readonly IGroupMemberRepository _memberRepository;
    private readonly IInvitationRepository _invitationRepository;
    private readonly IInvitationLinkService _linkService;

    public ResolveInvitationHandler(
        IGroupRepository groupRepository,
        IGroupMemberRepository memberRepository,
        IInvitationRepository invitationRepository,
        IInvitationLinkService linkService)
    {
        _groupRepository = groupRepository;
        _memberRepository = memberRepository;
        _invitationRepository = invitationRepository;
        _linkService = linkService;
    }

    public async Task<ResolveInvitationResponse> Handle(ResolveInvitationQuery request, CancellationToken ct)
    {
        if (!_linkService.TryGetToken(request.Link?.Trim(), out var token))
            throw new RequestException(RequestError.Validation, "Некорректная инвайт-ссылка");

        var invitation = await _invitationRepository.GetByTokenAsync(token, ct);
        if (invitation is null)
            throw new RequestException(RequestError.NotFound, "Инвайт-ссылка не найдена");

        if (!invitation.IsActive())
            throw new RequestException(RequestError.Gone, "Лимит использований приглашения исчерпан");

        var group = await _groupRepository.GetByIdAsync(invitation.GroupId, ct);
        if (group is null)
            throw new RequestException(RequestError.NotFound, "Группа не найдена");

        var userCount = await _memberRepository.CountByGroupIdAsync(group.Id, ct);

        var groupDto = new InvitationGroupDto(
            group.Id,
            group.Name,
            group.Description,
            userCount);

        return new ResolveInvitationResponse(
            invitation.Role.ToString().ToLowerInvariant(),
            groupDto);
    }
}