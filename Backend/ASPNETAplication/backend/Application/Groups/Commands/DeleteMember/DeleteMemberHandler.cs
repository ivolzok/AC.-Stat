using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Domain.Enums;
using MediatR;

namespace Backend.Application.Groups.Commands.DeleteMember;

internal sealed class DeleteMemberHandler : IRequestHandler<DeleteMemberCommand>
{
    private readonly IGroupRepository _groupRepository;
    private readonly IGroupMemberRepository _memberRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteMemberHandler(
        IGroupRepository groupRepository,
        IGroupMemberRepository memberRepository,
        IUnitOfWork unitOfWork)
    {
        _groupRepository = groupRepository;
        _memberRepository = memberRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteMemberCommand request, CancellationToken ct)
    {
        var groupExists = await _groupRepository.ExistsAsync(request.GroupId, ct);

        if (!groupExists)
            throw new RequestException(RequestError.NotFound, "Группа не найдена");

        var currentMember = await _memberRepository.GetAsync(request.UserId, request.GroupId, ct);

        if (currentMember is null || currentMember.Role != GroupRoleType.Manager)
            throw new RequestException(RequestError.Forbidden, "Недостаточно прав для удаления участника");

        var targetMember = await _memberRepository.GetAsync(request.MemberId, request.GroupId, ct);

        if (targetMember is null)
            throw new RequestException(RequestError.NotFound, "Участник не найден");

        if (targetMember.Role == GroupRoleType.Manager)
            throw new RequestException(RequestError.Forbidden, "Нельзя удалить менеджера группы");

        _memberRepository.Remove(targetMember);

        await _unitOfWork.SaveChangesAsync(ct);
    }
}