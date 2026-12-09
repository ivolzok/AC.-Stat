using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Domain.Entities.Groups;
using Backend.Domain.Enums;
using MediatR;

namespace Backend.Application.Groups.Commands.CreateGroup;

internal sealed class CreateGroupHandler : IRequestHandler<CreateGroupCommand>
{
    private readonly IUserRepository _userRepository;
    private readonly IGroupRepository _groupRepository;
    private readonly IGroupMemberRepository _memberRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateGroupHandler(
        IUserRepository userRepository,
        IGroupRepository groupRepository,
        IGroupMemberRepository memberRepository,
        IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _groupRepository = groupRepository;
        _memberRepository = memberRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(CreateGroupCommand request, CancellationToken ct)
    {
        var name = request.Name?.Trim();
        var description = request.Description?.Trim();
        GroupCommandValidation.ValidateDetails(name, description);

        var isTeacher = await _userRepository.IsTeacherAsync(request.UserId, ct);
        if (!isTeacher)
            throw new RequestException(RequestError.Forbidden, "Создать группу можно только со статусом Teacher");

        var group = new Group(name, description);

        var member = new UserToGroup(request.UserId, group, GroupRoleType.Manager);

        _groupRepository.Add(group, ct);
        _memberRepository.Add(member, ct);

        await _unitOfWork.SaveChangesAsync(ct);
    }
}