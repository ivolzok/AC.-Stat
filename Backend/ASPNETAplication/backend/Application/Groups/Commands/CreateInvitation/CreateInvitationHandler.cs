using System.Security.Cryptography;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Domain.Entities.Groups;
using Backend.Domain.Enums;
using MediatR;

namespace Backend.Application.Groups.Commands.CreateInvitation;

internal sealed class CreateInvitationHandler : IRequestHandler<CreateInvitationCommand>
{
    private readonly IGroupRepository _groupRepository;
    private readonly IGroupMemberRepository _memberRepository;
    private readonly IInvitationRepository _invitationRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateInvitationHandler(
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

    public async Task Handle(CreateInvitationCommand request, CancellationToken ct)
    {
        var groupExists = await _groupRepository.ExistsAsync(request.GroupId, ct);
        if (!groupExists)
            throw new RequestException(RequestError.NotFound, "Группа не найдена");

        var member = await _memberRepository.GetAsync(request.UserId, request.GroupId, ct);
        if (member is null || member.Role != GroupRoleType.Manager)
            throw new RequestException(RequestError.Forbidden, "Недостаточно прав для создания инвайт-ссылки");

        if (request.MaxUses <= 0)
            throw new RequestException(RequestError.Validation, 
                "Поле должно быть положительным числом", field: "maxUses");

        var role = GroupCommandValidation.ParseRole(request.Role?.Trim());

        var token = Convert.ToHexString(
                RandomNumberGenerator.GetBytes(32))
            .ToLowerInvariant();

        var invitation = new Invitation(
            request.GroupId,
            token,
            role,
            request.MaxUses);

        _invitationRepository.Add(invitation, ct);

        await _unitOfWork.SaveChangesAsync(ct);
    }
}