using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Application.Interfaces.Services;
using Backend.Domain.Entities.Groups;
using MediatR;

namespace Backend.Application.Groups.Commands.JoinGroup;

internal sealed class JoinGroupHandler : IRequestHandler<JoinGroupCommand>
{
    private readonly IGroupRepository _groupRepository;
    private readonly IGroupMemberRepository _memberRepository;
    private readonly IInvitationRepository _invitationRepository;
    private readonly IInvitationLinkService _linkService;
    private readonly IUnitOfWork _unitOfWork;

    public JoinGroupHandler(
        IGroupRepository groupRepository,
        IGroupMemberRepository memberRepository,
        IInvitationRepository invitationRepository,
        IInvitationLinkService linkService,
        IUnitOfWork unitOfWork)
    {
        _groupRepository = groupRepository;
        _memberRepository = memberRepository;
        _invitationRepository = invitationRepository;
        _linkService = linkService;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(JoinGroupCommand request, CancellationToken ct)
    {
        if (!_linkService.TryGetToken(request.Link?.Trim(), out var token))
            throw new RequestException(RequestError.Validation, "Некорректная инвайт-ссылка");

        var invitation = await _invitationRepository.GetByTokenAsync(token, ct);
        if (invitation is null)
            throw new RequestException(RequestError.NotFound, "Инвайт-ссылка не найдена");

        var groupExists = await _groupRepository.ExistsAsync(invitation.GroupId, ct);
        if (!groupExists)
            throw new RequestException(RequestError.NotFound, "Группа не найдена");

        var memberExists = await _memberRepository.ExistsAsync(request.UserId, invitation.GroupId, ct);
        if (memberExists)
            throw new RequestException(RequestError.Conflict, "Вы уже состоите в этой группе");

        if (!invitation.IsActive())
            throw new RequestException(RequestError.Gone, "Лимит использований приглашения исчерпан");

        var member = new UserToGroup(
            request.UserId,
            invitation.GroupId,
            invitation.Role);

        _memberRepository.Add(member, ct);

        invitation.IncrementUses();

        await _unitOfWork.SaveChangesAsync(ct);
    }
}