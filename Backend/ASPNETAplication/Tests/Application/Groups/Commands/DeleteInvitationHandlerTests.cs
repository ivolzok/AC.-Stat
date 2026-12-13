using Backend.Application.Exceptions;
using Backend.Application.Groups.Commands.DeleteInvitation;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Domain.Entities.Groups;
using Backend.Domain.Enums;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Groups.Commands;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class DeleteInvitationHandlerTests : HandlerTestBase
{
    private readonly Mock<IGroupRepository> _groupRepository = new(MockBehavior.Strict);
    private readonly Mock<IGroupMemberRepository> _memberRepository = new(MockBehavior.Strict);
    private readonly Mock<IInvitationRepository> _invitationRepository = new(MockBehavior.Strict);
    private readonly Mock<IUnitOfWork> _unitOfWork = new(MockBehavior.Strict);

    private DeleteInvitationHandler CreateHandler() => new(
        _groupRepository.Object,
        _memberRepository.Object,
        _invitationRepository.Object,
        _unitOfWork.Object);

    [Test]
    public void HandleRejectsMissingGroup()
    {
        var request = new DeleteInvitationCommand(11, 22, 33);

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public void HandleRejectsStudent()
    {
        var request = new DeleteInvitationCommand(11, 22, 33);

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync(new UserToGroup(request.UserId, request.GroupId, GroupRoleType.Student));

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Forbidden);
    }

    [Test]
    public void HandleRejectsMissingInvitation()
    {
        var request = new DeleteInvitationCommand(11, 22, 33);

        ArrangeManagerAccess(request);

        _invitationRepository.Setup(x => x.GetByIdAsync(request.GroupId, request.InviteId, Ct))
            .ReturnsAsync((Invitation?)null);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public async Task HandleRemovesInvitationAndSaves()
    {
        var request = new DeleteInvitationCommand(11, 22, 33);

        ArrangeManagerAccess(request);

        var invitation = new Invitation(22, "token", GroupRoleType.Student, 3);

        _invitationRepository.Setup(x => x.GetByIdAsync(request.GroupId, request.InviteId, Ct))
            .ReturnsAsync(invitation);

        _invitationRepository.Setup(x => x.Remove(invitation));

        _unitOfWork.Setup(x => x.SaveChangesAsync(Ct)).ReturnsAsync(1);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        _invitationRepository.Verify(x => x.Remove(invitation), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }

    private void ArrangeManagerAccess(DeleteInvitationCommand request)
    {
        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync(new UserToGroup(request.UserId, request.GroupId, GroupRoleType.Manager));
    }
}
