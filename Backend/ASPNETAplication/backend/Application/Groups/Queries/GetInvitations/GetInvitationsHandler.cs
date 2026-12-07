using Backend.Application.Exceptions;
using Backend.Application.Groups.DTOs;
using Backend.Application.Interfaces.Services;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Domain.Enums;
using MediatR;

namespace Backend.Application.Groups.Queries.GetInvitations;

internal sealed class GetInvitationsHandler : IRequestHandler<GetInvitationsQuery, GetInvitationsResponse>
{
    private readonly IGroupRepository _groupRepository;
    private readonly IGroupMemberRepository _memberRepository;
    private readonly IInvitationRepository _invitationRepository;
    private readonly IInvitationLinkService _linkService;

    public GetInvitationsHandler(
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

    public async Task<GetInvitationsResponse> Handle(GetInvitationsQuery request, CancellationToken ct)
    {
        var groupExists = await _groupRepository.ExistsAsync(request.GroupId, ct);

        if (!groupExists)
            throw new RequestException(RequestError.NotFound, "Группа не найдена");

        var member = await _memberRepository.GetAsync(request.UserId, request.GroupId, ct);

        if (member is null || member.Role != GroupRoleType.Manager)
            throw new RequestException(RequestError.Forbidden, "Недостаточно прав для просмотра инвайт-ссылки");

        var invitations = await _invitationRepository.GetActiveByGroupIdAsync(request.GroupId, ct);

        var invites = invitations
            .Select(invitation => new InvitationDto(
                invitation.Id,
                _linkService.BuildLink(invitation.Token),
                invitation.MaxUses,
                invitation.Role.ToString().ToLowerInvariant()))
            .ToList();

        return new GetInvitationsResponse(invites);
    }
}