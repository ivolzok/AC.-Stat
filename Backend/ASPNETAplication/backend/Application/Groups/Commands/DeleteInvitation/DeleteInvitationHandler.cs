using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Domain.Enums;
using MediatR;

namespace Backend.Application.Groups.Commands.DeleteInvitation;

internal sealed class DeleteInvitationHandler : IRequestHandler<DeleteInvitationCommand>
{
    private readonly IGroupRepository _groupRepository;
    private readonly IGroupMemberRepository _memberRepository;
    private readonly IInvitationRepository _invitationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteInvitationHandler(
        IGroupRepository groupRepository,
        IGroupMemberRepository memberRepository,
        IInvitationRepository invitationRepository,
        IUnitOfWork unitOfWork)
    {
        _groupRepository = groupRepository;
        _memberRepository = memberRepository;
        _invitationRepository = invitationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteInvitationCommand request, CancellationToken ct)
    {
        var groupExists = await _groupRepository.ExistsAsync(request.GroupId, ct);

        if (!groupExists)
            throw new RequestException(RequestError.NotFound, "Группа не найдена");

        var member = await _memberRepository.GetAsync(request.UserId, request.GroupId, ct);

        if (member is null || member.Role != GroupRoleType.Manager)
            throw new RequestException(RequestError.Forbidden, "Недостаточно прав для удаления инвайт-ссылки");

        var invitation = await _invitationRepository.GetByIdAsync(request.GroupId, request.InviteId, ct);

        if (invitation is null)
            throw new RequestException(RequestError.NotFound, "Инвайт ссылка не найдена");

        _invitationRepository.Remove(invitation);

        await _unitOfWork.SaveChangesAsync(ct);
    }
}