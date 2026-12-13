using Backend.Application.Exceptions;
using Backend.Application.Groups.Commands.UpdateGroup;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Domain.Entities.Groups;
using Backend.Domain.Enums;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Groups.Commands;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class UpdateGroupHandlerTests : HandlerTestBase
{
    private readonly Mock<IGroupRepository> _groupRepository = new(MockBehavior.Strict);
    private readonly Mock<IGroupMemberRepository> _memberRepository = new(MockBehavior.Strict);
    private readonly Mock<IUnitOfWork> _unitOfWork = new(MockBehavior.Strict);

    private UpdateGroupHandler CreateHandler() => new(
        _groupRepository.Object,
        _memberRepository.Object,
        _unitOfWork.Object);

    [Test]
    public void HandleRejectsMissingGroup()
    {
        var request = new UpdateGroupCommand(11, 22, " New ", " New description ");

        _groupRepository.Setup(x => x.GetByIdAsync(request.GroupId, Ct)).ReturnsAsync((Group?)null);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public void HandleRejectsStudent()
    {
        var request = new UpdateGroupCommand(11, 22, " New ", " New description ");
        var group = TestEntities.WithId(new Group("Group", "Description"), request.GroupId);

        _groupRepository.Setup(x => x.GetByIdAsync(request.GroupId, Ct)).ReturnsAsync(group);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync(new UserToGroup(request.UserId, request.GroupId, GroupRoleType.Student));

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Forbidden);
    }

    [Test]
    public async Task HandleUpdatesGroupAndSaves()
    {
        var request = new UpdateGroupCommand(11, 22, " New ", " New description ");
        var group = TestEntities.WithId(new Group("Group", "Description"), request.GroupId);

        ArrangeManagedGroup(request, group);

        _unitOfWork.Setup(x => x.SaveChangesAsync(Ct)).ReturnsAsync(1);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(group.Name, Is.EqualTo("New"));
        Assert.That(group.Description, Is.EqualTo("New description"));

        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }

    [TestCase(null, "", "name")]
    [TestCase("Group", null, "description")]
    public void HandleValidatesDetailsBeforeUpdatingGroup(string? name, string? description, string field)
    {
        var request = new UpdateGroupCommand(11, 22, name!, description!);
        var group = TestEntities.WithId(new Group("Group", "Description"), request.GroupId);

        ArrangeManagedGroup(request, group);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Validation, field);
    }

    private void ArrangeManagedGroup(UpdateGroupCommand request, Group group)
    {
        _groupRepository.Setup(x => x.GetByIdAsync(request.GroupId, Ct)).ReturnsAsync(group);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync(new UserToGroup(request.UserId, request.GroupId, GroupRoleType.Manager));
    }
}
