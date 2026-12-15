using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Domain.Enums;
using MediatR;

namespace Backend.Application.Groups.Commands.UpdateGroup;

internal sealed class UpdateGroupHandler : IRequestHandler<UpdateGroupCommand>
{
    private readonly IGroupRepository _groupRepository;
    private readonly IGroupMemberRepository _memberRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateGroupHandler(
        IGroupRepository groupRepository,
        IGroupMemberRepository memberRepository,
        IUnitOfWork unitOfWork)
    {
        _groupRepository = groupRepository;
        _memberRepository = memberRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(UpdateGroupCommand request, CancellationToken ct)
    {
        var group = await _groupRepository.GetByIdAsync(request.GroupId, ct);
        if (group is null)
            throw new RequestException(RequestError.NotFound, "Группа не найдена");

        var member = await _memberRepository.GetAsync(request.UserId, request.GroupId, ct);
        if (member is null || member.Role != GroupRoleType.Manager)
            throw new RequestException(RequestError.Forbidden, "Недостаточно прав для редактирования группы");

        var name = request.Name?.Trim();
        var description = request.Description?.Trim();
        GroupCommandValidation.ValidateDetails(name, description);

        group.UpdateDetails(name, description);

        await _unitOfWork.SaveChangesAsync(ct);
    }
}