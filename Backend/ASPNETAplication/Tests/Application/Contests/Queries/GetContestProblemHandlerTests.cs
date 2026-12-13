using Backend.Application.Contests.DTOs;
using Backend.Application.Contests.Queries.GetContestProblem;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Contests;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Domain.Entities.Groups;
using Backend.Domain.Enums;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Contests.Queries;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class GetContestProblemHandlerTests : HandlerTestBase
{
    private readonly Mock<IGroupRepository> _groupRepository = new(MockBehavior.Strict);
    private readonly Mock<IGroupMemberRepository> _memberRepository = new(MockBehavior.Strict);
    private readonly Mock<IContestProblemRepository> _contestProblemRepository = new(MockBehavior.Strict);

    private GetContestProblemHandler CreateHandler() => new(
        _groupRepository.Object,
        _memberRepository.Object,
        _contestProblemRepository.Object);

    [Test]
    public void HandleRejectsMissingGroup()
    {
        var request = new GetContestProblemQuery(11, 22, 33, 44);

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public void HandleRejectsNonMember()
    {
        var request = new GetContestProblemQuery(11, 22, 33, 44);

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync((UserToGroup?)null);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Forbidden);
    }

    [Test]
    public void HandleRejectsMissingContest()
    {
        var request = new GetContestProblemQuery(11, 22, 33, 44);

        ArrangeManagerAccess(request);

        _contestProblemRepository.Setup(
            x => x.GetProblemDetailsAsync(
                request.GroupId,
                request.ContestId,
                request.ContestProblemId,
                true,
                It.IsAny<DateTime>(),
                Ct))
            .ReturnsAsync(((bool, ContestProblemDetailsDto?)?)null);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public void HandleRejectsHiddenProblems()
    {
        var request = new GetContestProblemQuery(11, 22, 33, 44);

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync(new UserToGroup(request.UserId, request.GroupId, GroupRoleType.Student));

        _contestProblemRepository.Setup(
            x => x.GetProblemDetailsAsync(
                request.GroupId,
                request.ContestId,
                request.ContestProblemId,
                false,
                It.IsAny<DateTime>(),
                Ct))
            .ReturnsAsync(((bool, ContestProblemDetailsDto?)?)(false, null));

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Forbidden);
    }

    [Test]
    public void HandleRejectsMissingProblem()
    {
        var request = new GetContestProblemQuery(11, 22, 33, 44);

        ArrangeManagerAccess(request);

        _contestProblemRepository.Setup(
            x => x.GetProblemDetailsAsync(
                request.GroupId,
                request.ContestId,
                request.ContestProblemId,
                true,
                It.IsAny<DateTime>(),
                Ct))
            .ReturnsAsync(((bool, ContestProblemDetailsDto?)?)(true, null));

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task HandleReturnsVisibleProblem(bool isManager)
    {
        var request = new GetContestProblemQuery(11, 22, 33, 44);

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync(
                new UserToGroup(
                    request.UserId,
                    request.GroupId,
                    isManager ? GroupRoleType.Manager : GroupRoleType.Student));

        var expected = new ContestProblemDetailsDto(
            44,
            "A",
            new(55, "Task", "https://example.com", "timus", "Statement"),
            300,
            ["dp"],
            10);

        _contestProblemRepository.Setup(
            x => x.GetProblemDetailsAsync(
                request.GroupId,
                request.ContestId,
                request.ContestProblemId,
                isManager,
                It.IsAny<DateTime>(),
                Ct))
            .ReturnsAsync(((bool, ContestProblemDetailsDto?)?)(true, expected));

        var result = await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.SameAs(expected));
    }

    private void ArrangeManagerAccess(GetContestProblemQuery request)
    {
        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync(new UserToGroup(request.UserId, request.GroupId, GroupRoleType.Manager));
    }
}
