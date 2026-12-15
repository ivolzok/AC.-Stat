using Backend.Application.Exceptions;
using Backend.Application.Groups.DTOs;
using Backend.Application.Groups.Queries.GetGroup;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Domain.Entities.Groups;
using Backend.Domain.Enums;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Groups.Queries;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class GetGroupHandlerTests : HandlerTestBase
{
    private readonly Mock<IGroupRepository> _groupRepository = new(MockBehavior.Strict);
    private readonly Mock<IGroupMemberRepository> _memberRepository = new(MockBehavior.Strict);

    private GetGroupHandler CreateHandler() => new(_groupRepository.Object, _memberRepository.Object);

    [Test]
    public void HandleRejectsMissingGroup()
    {
        var request = new GetGroupQuery(11, 22);

        _groupRepository.Setup(x => x.GetByIdAsync(request.GroupId, Ct)).ReturnsAsync((Group?)null);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public void HandleRejectsNonMember()
    {
        var request = new GetGroupQuery(11, 22);
        var group = TestEntities.WithId(new Group("Group", "Description"), request.GroupId);

        _groupRepository.Setup(x => x.GetByIdAsync(request.GroupId, Ct)).ReturnsAsync(group);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync((UserToGroup?)null);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Forbidden);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task HandleMapsGroupRoleAndMemberCount(bool isManager)
    {
        var request = new GetGroupQuery(11, 22);
        var group = TestEntities.WithId(new Group("Group", "Description"), request.GroupId);

        _groupRepository.Setup(x => x.GetByIdAsync(request.GroupId, Ct)).ReturnsAsync(group);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync(
                new UserToGroup(
                    request.UserId,
                    request.GroupId,
                    isManager ? GroupRoleType.Manager : GroupRoleType.Student));

        _memberRepository.Setup(x => x.CountByGroupIdAsync(request.GroupId, Ct)).ReturnsAsync(5);

        var result = await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(
            result,
            Is.EqualTo(new GroupDto(22, "Group", "Description", isManager ? "manager" : "student", 5)));
    }
}
