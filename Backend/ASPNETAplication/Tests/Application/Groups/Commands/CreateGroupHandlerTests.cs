using Backend.Application.Exceptions;
using Backend.Application.Groups.Commands.CreateGroup;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Domain.Entities.Groups;
using Backend.Domain.Enums;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Groups.Commands;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class CreateGroupHandlerTests : HandlerTestBase
{
    private readonly Mock<IUserRepository> _userRepository = new(MockBehavior.Strict);
    private readonly Mock<IGroupRepository> _groupRepository = new(MockBehavior.Strict);
    private readonly Mock<IGroupMemberRepository> _memberRepository = new(MockBehavior.Strict);
    private readonly Mock<IUnitOfWork> _unitOfWork = new(MockBehavior.Strict);

    private CreateGroupHandler CreateHandler() => new(
        _userRepository.Object,
        _groupRepository.Object,
        _memberRepository.Object,
        _unitOfWork.Object);

    [Test]
    public void HandleRejectsNonTeacher()
    {
        var request = new CreateGroupCommand(11, " Group ", " Description ");

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Forbidden);
    }

    [Test]
    public async Task HandleCreatesGroupWithManagerAndSaves()
    {
        var request = new CreateGroupCommand(11, " Group ", " Description ");

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);
        Group? group = null;
        UserToGroup? member = null;

        ArrangeGroupCreation(item => group = item, item => member = item);

        _unitOfWork.Setup(x => x.SaveChangesAsync(Ct))
            .Callback(() =>
            {
                Assert.That(group, Is.Not.Null);
                Assert.That(member, Is.Not.Null);
            })
            .ReturnsAsync(1);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(group, Is.Not.Null);
        var savedGroup = group!;
        Assert.That(savedGroup.Name, Is.EqualTo("Group"));
        Assert.That(savedGroup.Description, Is.EqualTo("Description"));
        Assert.That(member, Is.Not.Null);
        var savedMember = member!;
        Assert.That(savedMember.UserId, Is.EqualTo(request.UserId));
        Assert.That(savedMember.Role, Is.EqualTo(GroupRoleType.Manager));
        Assert.That(savedMember.Group, Is.SameAs(group));

        _groupRepository.Verify(x => x.Add(It.IsAny<Group>(), Ct), Times.Once);
        _memberRepository.Verify(x => x.Add(It.IsAny<UserToGroup>(), Ct), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }

    [Test]
    public void HandleValidatesDetailsBeforeCreatingGroup()
    {
        var request = new CreateGroupCommand(11, " ", "");

        RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.Validation,
            "name");
    }

    private void ArrangeGroupCreation(Action<Group> captureGroup, Action<UserToGroup> captureMember)
    {
        _groupRepository.Setup(x => x.Add(It.IsAny<Group>(), Ct))
            .Callback<Group, CancellationToken>((item, _) => captureGroup(item));

        _memberRepository.Setup(x => x.Add(It.IsAny<UserToGroup>(), Ct))
            .Callback<UserToGroup, CancellationToken>((item, _) => captureMember(item));
    }
}
