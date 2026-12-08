using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Contests;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Domain.Enums;
using MediatR;

namespace Backend.Application.Contests.Commands.DeleteContest;

internal sealed class DeleteContestHandler : IRequestHandler<DeleteContestCommand>
{
    private readonly IGroupRepository _groupRepository;
    private readonly IGroupMemberRepository _memberRepository;
    private readonly IContestRepository _contestRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteContestHandler(
        IGroupRepository groupRepository,
        IGroupMemberRepository memberRepository,
        IContestRepository contestRepository,
        IUnitOfWork unitOfWork)
    {
        _groupRepository = groupRepository;
        _memberRepository = memberRepository;
        _contestRepository = contestRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteContestCommand request, CancellationToken ct)
    {
        var groupExists = await _groupRepository.ExistsAsync(request.GroupId, ct);
        if (!groupExists)
            throw new RequestException(RequestError.NotFound, "Группа не найдена");

        var member = await _memberRepository.GetAsync(request.UserId, request.GroupId, ct);
        if (member is null)
            throw new RequestException(RequestError.Forbidden, "Нет доступа к этой группе");

        if (member.Role != GroupRoleType.Manager)
            throw new RequestException(RequestError.Forbidden, "Только менеджер может удалить контест");

        var contest = await _contestRepository.GetByIdAsync(request.GroupId, request.ContestId, ct);
        if (contest is null)
            throw new RequestException(RequestError.NotFound, "Контест не найден");

        _contestRepository.Remove(contest);

        await _unitOfWork.SaveChangesAsync(ct);
    }
}
