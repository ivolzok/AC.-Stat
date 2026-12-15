using Backend.Application.Exceptions;
using Backend.Application.Groups.Commands.DeleteMember;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Domain.Entities.Groups;
using Backend.Domain.Enums;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Groups.Commands;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class DeleteMemberHandlerTests : HandlerTestBase
{
    private readonly Mock<IGroupRepository> _groupRepository = new(MockBehavior.Strict);
    private readonly Mock<IGroupMemberRepository> _memberRepository = new(MockBehavior.Strict);
    private readonly Mock<IUnitOfWork> _unitOfWork = new(MockBehavior.Strict);

    private DeleteMemberHandler CreateHandler() => new(
        _groupRepository.Object,
        _memberRepository.Object,
        _unitOfWork.Object);

    [Test]
    public void HandleRejectsMissingGroup()
    {
        var request = new DeleteMemberCommand(11, 22, 33);

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public void HandleRejectsStudent()
    {
        var request = new DeleteMemberCommand(11, 22, 33);

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync(new UserToGroup(request.UserId, request.GroupId, GroupRoleType.Student));

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Forbidden);
    }

    [Test]
    public void HandleRejectsMissingTargetMember()
    {
        var request = new DeleteMemberCommand(11, 22, 33);

        ArrangeManagerAccess(request);

        _memberRepository.Setup(x => x.GetAsync(request.MemberId, request.GroupId, Ct))
            .ReturnsAsync((UserToGroup?)null);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public void HandleRejectsManagerTarget()
    {
        var request = new DeleteMemberCommand(11, 22, 33);

        ArrangeManagerAccess(request);

        _memberRepository.Setup(x => x.GetAsync(request.MemberId, request.GroupId, Ct))
            .ReturnsAsync(new UserToGroup(request.MemberId, request.GroupId, GroupRoleType.Manager));

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Forbidden);
    }

    [Test]
    public async Task HandleRemovesStudentAndSaves()
    {
        var request = new DeleteMemberCommand(11, 22, 33);

        ArrangeManagerAccess(request);

        var target = new UserToGroup(request.MemberId, request.GroupId, GroupRoleType.Student);

        _memberRepository.Setup(x => x.GetAsync(request.MemberId, request.GroupId, Ct)).ReturnsAsync(target);

        _memberRepository.Setup(x => x.Remove(target));

        _unitOfWork.Setup(x => x.SaveChangesAsync(Ct)).ReturnsAsync(1);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        _memberRepository.Verify(x => x.Remove(target), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }

    private void ArrangeManagerAccess(DeleteMemberCommand request)
    {
        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync(new UserToGroup(request.UserId, request.GroupId, GroupRoleType.Manager));
    }
}
