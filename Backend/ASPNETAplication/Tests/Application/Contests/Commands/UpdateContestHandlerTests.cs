using Backend.Application.Contests.Commands.UpdateContest;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Contests;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Domain.Entities.Contests;
using Backend.Domain.Entities.Groups;
using Backend.Domain.Enums;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Contests.Commands;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class UpdateContestHandlerTests : HandlerTestBase
{
    private readonly Mock<IGroupRepository> _groupRepository = new(MockBehavior.Strict);
    private readonly Mock<IGroupMemberRepository> _memberRepository = new(MockBehavior.Strict);
    private readonly Mock<IContestRepository> _contestRepository = new(MockBehavior.Strict);
    private readonly Mock<IUnitOfWork> _unitOfWork = new(MockBehavior.Strict);

    private UpdateContestHandler CreateHandler() => new(
        _groupRepository.Object,
        _memberRepository.Object,
        _contestRepository.Object,
        _unitOfWork.Object);

    [Test]
    public void HandleRejectsMissingGroup()
    {
        var request = CreateUpdateContestRequest();

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public void HandleRejectsStudent()
    {
        var request = CreateUpdateContestRequest();

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync(new UserToGroup(request.UserId, request.GroupId, GroupRoleType.Student));

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Forbidden);
    }

    [Test]
    public void HandleRejectsMissingContest()
    {
        var request = CreateUpdateContestRequest();

        ArrangeManagerAccess(request);

        _contestRepository.Setup(x => x.GetByIdAsync(request.GroupId, request.ContestId, Ct))
            .ReturnsAsync((Contest?)null);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public void HandleRejectsDuplicateName()
    {
        var request = CreateUpdateContestRequest();

        ArrangeManagerAccess(request);

        var contest = TestEntities.WithId(
            new Contest(22, "Old", "", TestEntities.Start.AddDays(-2), TestEntities.End.AddDays(-2)),
            33);

        _contestRepository.Setup(x => x.GetByIdAsync(request.GroupId, request.ContestId, Ct))
            .ReturnsAsync(contest);

        _contestRepository.Setup(x => x.ExistsByNameAsync(request.GroupId, "New", contest.Id, Ct))
            .ReturnsAsync(true);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Conflict);
    }

    [Test]
    public async Task HandleUpdatesDetailsAndSaves()
    {
        var request = CreateUpdateContestRequest();

        ArrangeManagerAccess(request);

        var contest = TestEntities.WithId(
            new Contest(22, "Old", "", TestEntities.Start.AddDays(-2), TestEntities.End.AddDays(-2)),
            33);

        _contestRepository.Setup(x => x.GetByIdAsync(request.GroupId, request.ContestId, Ct))
            .ReturnsAsync(contest);

        _contestRepository.Setup(x => x.ExistsByNameAsync(request.GroupId, "New", contest.Id, Ct))
            .ReturnsAsync(false);

        _unitOfWork.Setup(x => x.SaveChangesAsync(Ct)).ReturnsAsync(1);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(contest.Name, Is.EqualTo("New"));
        Assert.That(contest.Description, Is.EqualTo("Description"));
        Assert.That(contest.StartsAt, Is.EqualTo(request.StartsAt));
        Assert.That(contest.EndsAt, Is.EqualTo(request.EndsAt));

        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }

    private static UpdateContestCommand CreateUpdateContestRequest() => new(
        11,
        22,
        33,
        " New ",
        " Description ",
        TestEntities.Start,
        TestEntities.End);

    private void ArrangeManagerAccess(UpdateContestCommand request)
    {
        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync(new UserToGroup(request.UserId, request.GroupId, GroupRoleType.Manager));
    }
}
