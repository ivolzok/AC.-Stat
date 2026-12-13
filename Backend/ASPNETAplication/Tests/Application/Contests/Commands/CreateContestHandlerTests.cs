using Backend.Application.Contests.Commands.CreateContest;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Contests;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Application.Interfaces.Repositories.Pools;
using Backend.Application.Pools.DTOs;
using Backend.Application.Problems.DTOs;
using Backend.Domain.Entities.Contests;
using Backend.Domain.Entities.Groups;
using Backend.Domain.Entities.Pools;
using Backend.Domain.Enums;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Contests.Commands;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class CreateContestHandlerTests : HandlerTestBase
{
    private readonly Mock<IGroupRepository> _groupRepository = new(MockBehavior.Strict);
    private readonly Mock<IGroupMemberRepository> _memberRepository = new(MockBehavior.Strict);
    private readonly Mock<IContestRepository> _contestRepository = new(MockBehavior.Strict);
    private readonly Mock<IContestProblemRepository> _contestProblemRepository = new(MockBehavior.Strict);
    private readonly Mock<IPoolRepository> _poolRepository = new(MockBehavior.Strict);
    private readonly Mock<IUnitOfWork> _unitOfWork = new(MockBehavior.Strict);

    private CreateContestHandler CreateHandler() => new(
        _groupRepository.Object,
        _memberRepository.Object,
        _contestRepository.Object,
        _contestProblemRepository.Object,
        _poolRepository.Object,
        _unitOfWork.Object);

    [Test]
    public void HandleRejectsMissingGroup()
    {
        var request = BuildCreateContestRequest();

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public void HandleRejectsNonMember()
    {
        var request = BuildCreateContestRequest();

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync((UserToGroup?)null);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Forbidden);
    }

    [Test]
    public void HandleRejectsStudent()
    {
        var request = BuildCreateContestRequest();

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync(new UserToGroup(request.UserId, request.GroupId, GroupRoleType.Student));

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Forbidden);
    }

    [Test]
    public void HandleRejectsDuplicateName()
    {
        var request = BuildCreateContestRequest();

        ArrangeManagerAccess(request);

        _contestRepository.Setup(x => x.ExistsByNameAsync(request.GroupId, "Contest", null, Ct))
            .ReturnsAsync(true);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Conflict);
    }

    [Test]
    public void HandleRejectsMissingPool()
    {
        var request = BuildCreateContestRequest();

        ArrangeAvailableContestName(request);

        _poolRepository.Setup(x => x.GetPoolDetailsAsync(request.UserId, request.PoolId, Ct))
            .ReturnsAsync((PoolDetailsDto?)null);

        var exception = RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.NotFound);

        Assert.That(exception.Message, Is.EqualTo("Пул не найден в ваших пулах"));
    }

    [TestCase(0, "Нельзя создать контест из пустого пула")]
    [TestCase(1, "Список задач должен полностью соответствовать выбранному пулу")]
    [TestCase(2, "Список задач должен полностью соответствовать выбранному пулу")]
    public void HandleRejectsEmptyOrMismatchingPool(int count, string message)
    {
        var request = BuildCreateContestRequest();

        ArrangeAvailableContestName(request);
        IReadOnlyList<MyProblemDto> problems = count switch
        {
            0 => [],
            1 => [new(71, new(101, "Task", "timus"), 200, [])],
            _ => [new(71, new(101, "Task", "timus"), 200, []), new(73, new(103, "Other", "acmp"), 300, [])]
        };

        _poolRepository.Setup(x => x.GetPoolDetailsAsync(request.UserId, request.PoolId, Ct))
            .ReturnsAsync(new PoolDetailsDto(33, "Pool", "", [], problems));

        var exception = RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.Validation,
            "pool.problems");

        Assert.That(exception.Message, Is.EqualTo(message));
    }

    [Test]
    public async Task HandleCopiesPoolSnapshotInPoolOrder()
    {
        var request = BuildCreateContestRequest();

        ArrangeAvailableContestName(request);

        ArrangePoolSnapshot(request);
        Contest? contest = null;
        var problems = new List<ContestProblem>();

        _contestRepository.Setup(x => x.Add(It.IsAny<Contest>(), Ct))
            .Callback<Contest, CancellationToken>((item, _) => contest = item);

        _contestProblemRepository.Setup(x => x.Add(It.IsAny<ContestProblem>(), Ct))
            .Callback<ContestProblem, CancellationToken>((item, _) => problems.Add(item));

        _unitOfWork.Setup(x => x.SaveChangesAsync(Ct))
            .Callback(() =>
            {
                Assert.That(contest, Is.Not.Null);
                Assert.That(problems, Has.Count.EqualTo(2));
            })
            .ReturnsAsync(1);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        AssertContestSnapshot(request, contest, problems);

        _contestRepository.Verify(x => x.Add(It.IsAny<Contest>(), Ct), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }

    [Test]
    public void HandleValidatesRequestedProblems()
    {
        var request = new CreateContestCommand(
            11,
            22,
            "Contest",
            "",
            TestEntities.Start,
            TestEntities.End,
            33,
            []);

        ArrangeManagerAccess(request);

        RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.Validation,
            "pool.problems");
    }

    private static CreateContestCommand BuildCreateContestRequest() => new(
        11,
        22,
        " Contest ",
        " Description ",
        TestEntities.Start,
        TestEntities.End,
        33,
        [new(72, 20), new(71, 10)]);

    private void ArrangeManagerAccess(CreateContestCommand request)
    {
        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync(new UserToGroup(request.UserId, request.GroupId, GroupRoleType.Manager));
    }

    private void ArrangeAvailableContestName(CreateContestCommand request)
    {
        ArrangeManagerAccess(request);

        _contestRepository.Setup(x => x.ExistsByNameAsync(request.GroupId, "Contest", null, Ct))
            .ReturnsAsync(false);
    }

    private static void AssertContestSnapshot(
        CreateContestCommand request,
        Contest? contest,
        List<ContestProblem> problems)
    {
        Assert.That(contest, Is.Not.Null);
        var savedContest = contest!;
        Assert.That(savedContest.Name, Is.EqualTo("Contest"));
        Assert.That(savedContest.GroupId, Is.EqualTo(request.GroupId));
        Assert.That(savedContest.Description, Is.EqualTo("Description"));
        Assert.That(savedContest.StartsAt, Is.EqualTo(request.StartsAt));
        Assert.That(savedContest.EndsAt, Is.EqualTo(request.EndsAt));
        Assert.That(problems.Select(x => x.ProblemId), Is.EqualTo(new[] { 101, 102 }));
        Assert.That(problems.Select(x => x.Position), Is.EqualTo(new[] { 0, 1 }));
        Assert.That(problems.Select(x => x.Points), Is.EqualTo(new[] { 10, 20 }));
        Assert.That(problems.Select(x => x.Rate), Is.EqualTo(new[] { 200, 400 }));
        Assert.That(problems[0].Tags, Is.EqualTo(new[] { "dp" }));
        Assert.That(problems[1].Tags, Is.EqualTo(new[] { "graphs" }));
        Assert.That(problems.All(x => ReferenceEquals(x.Contest, contest)), Is.True);
    }

    private void ArrangePoolSnapshot(CreateContestCommand request)
    {
        var pool = new PoolDetailsDto(
            33,
            "Pool",
            "",
            [],
            [
                new(71, new(101, "First", "timus"), 200, ["dp"]),
                new(72, new(102, "Second", "acmp"), 400, ["graphs"])
            ]);

        _poolRepository.Setup(x => x.GetPoolDetailsAsync(request.UserId, request.PoolId, Ct))
            .ReturnsAsync(pool);
    }
}
