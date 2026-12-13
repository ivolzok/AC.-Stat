using Backend.Application.Contests.DTOs;
using Backend.Application.Contests.Queries.GetContest;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Contests;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Domain.Entities.Contests;
using Backend.Domain.Entities.Groups;
using Backend.Domain.Enums;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Contests.Queries;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class GetContestHandlerTests : HandlerTestBase
{
    private readonly Mock<IGroupRepository> _groupRepository = new(MockBehavior.Strict);
    private readonly Mock<IGroupMemberRepository> _memberRepository = new(MockBehavior.Strict);
    private readonly Mock<IContestRepository> _contestRepository = new(MockBehavior.Strict);

    private GetContestHandler CreateHandler() => new(
        _groupRepository.Object,
        _memberRepository.Object,
        _contestRepository.Object);

    [Test]
    public void HandleRejectsMissingGroup()
    {
        var request = new GetContestQuery(11, 22, 33);

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public void HandleRejectsNonMember()
    {
        var request = new GetContestQuery(11, 22, 33);

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync((UserToGroup?)null);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Forbidden);
    }

    [Test]
    public void HandleRejectsMissingContest()
    {
        var request = new GetContestQuery(11, 22, 33);

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync(new UserToGroup(request.UserId, request.GroupId, GroupRoleType.Manager));

        _contestRepository.Setup(
            x => x.GetContestDetailsAsync(request.GroupId, request.ContestId, true, It.IsAny<DateTime>(), Ct))
            .ReturnsAsync((ContestDetailsDto?)null);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task HandlePassesVisibilityAndReturnsDetails(bool isManager)
    {
        var request = new GetContestQuery(11, 22, 33);

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync(
                new UserToGroup(
                    request.UserId,
                    request.GroupId,
                    isManager ? GroupRoleType.Manager : GroupRoleType.Student));

        var expected = new ContestDetailsDto(33, "Contest", "", TestEntities.Start, TestEntities.End, 0, []);

        _contestRepository.Setup(
            x => x.GetContestDetailsAsync(
                request.GroupId,
                request.ContestId,
                isManager,
                It.Is<DateTime>(date => date.Kind == DateTimeKind.Utc),
                Ct))
            .ReturnsAsync(expected);

        var result = await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.SameAs(expected));
    }
}
