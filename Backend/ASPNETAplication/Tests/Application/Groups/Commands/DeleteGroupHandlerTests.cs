using Backend.Application.Exceptions;
using Backend.Application.Groups.Commands.DeleteGroup;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Domain.Entities.Groups;
using Backend.Domain.Enums;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Groups.Commands;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class DeleteGroupHandlerTests : HandlerTestBase
{
    private readonly Mock<IGroupRepository> _groupRepository = new(MockBehavior.Strict);
    private readonly Mock<IGroupMemberRepository> _memberRepository = new(MockBehavior.Strict);
    private readonly Mock<IUnitOfWork> _unitOfWork = new(MockBehavior.Strict);

    private DeleteGroupHandler CreateHandler() => new(
        _groupRepository.Object,
        _memberRepository.Object,
        _unitOfWork.Object);

    [Test]
    public void HandleRejectsMissingGroup()
    {
        var request = new DeleteGroupCommand(11, 22);

        _groupRepository.Setup(x => x.GetByIdAsync(request.GroupId, Ct)).ReturnsAsync((Group?)null);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public void HandleRejectsStudent()
    {
        var request = new DeleteGroupCommand(11, 22);
        var group = TestEntities.WithId(new Group("Group", "Description"), request.GroupId);

        _groupRepository.Setup(x => x.GetByIdAsync(request.GroupId, Ct)).ReturnsAsync(group);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync(new UserToGroup(request.UserId, request.GroupId, GroupRoleType.Student));

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Forbidden);
    }

    [Test]
    public async Task HandleRemovesGroupAndSaves()
    {
        var request = new DeleteGroupCommand(11, 22);
        var group = TestEntities.WithId(new Group("Group", "Description"), request.GroupId);

        _groupRepository.Setup(x => x.GetByIdAsync(request.GroupId, Ct)).ReturnsAsync(group);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync(new UserToGroup(request.UserId, request.GroupId, GroupRoleType.Manager));

        _groupRepository.Setup(x => x.Remove(group));

        _unitOfWork.Setup(x => x.SaveChangesAsync(Ct)).ReturnsAsync(1);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        _groupRepository.Verify(x => x.Remove(group), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }
}
