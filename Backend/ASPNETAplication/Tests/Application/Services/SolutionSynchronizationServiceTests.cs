using Backend.Application.Services;
using Backend.Application.ServicesDTOs;
using Backend.Application.Interfaces.Parsers;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Interfaces.Repositories.Solutions;
using Backend.Domain.Entities.Users;
using Backend.Domain.Entities.Solutions;
using Backend.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Services;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class SolutionSynchronizationServiceTests : HandlerTestBase
{
    private readonly Mock<IUserLinkRepository> _links = new(MockBehavior.Strict);
    private readonly Mock<ISolutionRepository> _solutions = new(MockBehavior.Strict);
    private readonly Mock<IPlatformClientFactory> _factory = new(MockBehavior.Strict);
    private readonly Mock<IPlatformClient> _client = new(MockBehavior.Strict);
    private readonly Mock<IUnitOfWork> _unit = new(MockBehavior.Strict);
    private static readonly DateTime Time = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
    private const int UserId = 7;
    private const PlatformType Platform = PlatformType.Timus;

    private SolutionSynchronizationService CreateService() => new(
        _links.Object,
        _solutions.Object,
        _factory.Object,
        _unit.Object,
        NullLogger<SolutionSynchronizationService>.Instance);

    private UserLink SetupSubmissions(IReadOnlyList<SubmissionDto> submissions, int cursor = 0)
    {
        var link = new UserLink(UserId, Platform, "account");
        link.UpdateLastSubmissionId(cursor);

        _links.Setup(x => x.GetAsync(UserId, Platform, Ct)).ReturnsAsync(link);

        _factory.Setup(x => x.GetPlatformClient(Platform)).Returns(_client.Object);

        _client.Setup(x => x.GetSubmissionsAsync("account", cursor, Ct)).ReturnsAsync(submissions);
        return link;
    }

    [Test]
    public async Task ReturnsWhenAccountMissing()
    {
        _links.Setup(x => x.GetAsync(UserId, Platform, Ct)).ReturnsAsync((UserLink?)null);

        await CreateService().SynchronizeAsync(UserId, Platform, Ct).ConfigureAwait(false);

        _links.Verify(x => x.GetAsync(UserId, Platform, Ct), Times.Once);
        _factory.VerifyNoOtherCalls();
        _solutions.VerifyNoOtherCalls();
        _unit.VerifyNoOtherCalls();
    }

    [Test]
    public async Task ReturnsWhenNoSubmissions()
    {
        var link = SetupSubmissions(Array.Empty<SubmissionDto>(), 50);

        await CreateService().SynchronizeAsync(UserId, Platform, Ct).ConfigureAwait(false);

        Assert.That(link.LastSubmissionId, Is.EqualTo(50));

        _client.Verify(x => x.GetSubmissionsAsync("account", 50, Ct), Times.Once);
        _solutions.VerifyNoOtherCalls();
        _unit.VerifyNoOtherCalls();
    }

    [Test]
    public async Task ProcessesOldestFirstAndSavesCursor()
    {
        var link = SetupSubmissions(
            new[]
            {
                new SubmissionDto(105, Time.AddSeconds(5), 10, SolutionStatusType.Failure),
                new SubmissionDto(104, Time.AddSeconds(4), 20, SolutionStatusType.Success),
                new SubmissionDto(103, Time.AddSeconds(3), 10, SolutionStatusType.Success),
                new SubmissionDto(102, Time.AddSeconds(2), 10, SolutionStatusType.Failure),
                new SubmissionDto(101, Time.AddSeconds(1), 30, SolutionStatusType.Failure)
            },
            100);
        var existing = new Solution(UserId, Platform, 20, SolutionStatusType.Failure, Time);
        var solved = new Solution(UserId, Platform, 30, SolutionStatusType.Success, Time);

        _solutions.Setup(
            x => x.GetByProblemIdsAsync(
                UserId,
                Platform,
                It.Is<IReadOnlyCollection<int>>(ids => ids.SequenceEqual(new[] { 10, 20, 30 })),
                Ct))
            .ReturnsAsync(new[] { existing, solved });
        Solution? added = null;

        _solutions.Setup(x => x.Add(It.IsAny<Solution>(), Ct))
            .Callback<Solution, CancellationToken>((value, _) => added = value);

        _unit.Setup(x => x.SaveChangesAsync(Ct))
            .Callback(() => Assert.That(link.LastSubmissionId, Is.EqualTo(105))).ReturnsAsync(1);

        await CreateService().SynchronizeAsync(UserId, Platform, Ct).ConfigureAwait(false);

        AssertSynchronizedSolutions(added, existing, solved);

        _solutions.Verify(x => x.Add(It.IsAny<Solution>(), Ct), Times.Once);
        _unit.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }

    [TestCase(0, 1, 0, DateTimeKind.Utc, "Invalid submission returned by platform client")]
    [TestCase(51, 0, 0, DateTimeKind.Utc, "Invalid submission returned by platform client")]
    [TestCase(51, 1, 2, DateTimeKind.Utc, "Invalid submission returned by platform client")]
    [TestCase(51, 1, 0, DateTimeKind.Local, "Invalid submission returned by platform client")]
    [TestCase(
        50,
        1,
        0,
        DateTimeKind.Utc,
        "Duplicate or previously processed submission returned by platform client")]
    public void RejectsInvalidSubmissionsBeforePersistence(
        int id,
        int problem,
        int status,
        DateTimeKind kind,
        string expectedMessage)
    {
        var submission = new SubmissionDto(
            id,
            DateTime.SpecifyKind(Time, kind),
            problem,
            (SolutionStatusType)status);
        var link = SetupSubmissions(new[] { submission }, 50);
        Assert.That(
            Assert.ThrowsAsync<InvalidOperationException>(
                () => CreateService().SynchronizeAsync(UserId, Platform, Ct))!.Message,
            Is.EqualTo(expectedMessage));
        Assert.That(link.LastSubmissionId, Is.EqualTo(50));

        _solutions.VerifyNoOtherCalls();
        _unit.VerifyNoOtherCalls();
    }

    [TestCase(true, "Duplicate or previously processed submission returned by platform client")]
    [TestCase(false, "Invalid submission returned by platform client")]
    public void RejectsDuplicateAndNullSubmissions(bool duplicate, string expectedMessage)
    {
        var submission = new SubmissionDto(51, Time, 1, SolutionStatusType.Success);
        var link = SetupSubmissions(new[] { submission, duplicate ? submission : null! }, 50);
        Assert.That(
            Assert.ThrowsAsync<InvalidOperationException>(
                () => CreateService().SynchronizeAsync(UserId, Platform, Ct))!.Message,
            Is.EqualTo(expectedMessage));
        Assert.That(link.LastSubmissionId, Is.EqualTo(50));

        _solutions.VerifyNoOtherCalls();
    }

    [Test]
    public void PropagatesClientError()
    {
        var link = SetupSubmissions(Array.Empty<SubmissionDto>(), 50);
        var error = new InvalidOperationException("client failed");

        _client.Setup(x => x.GetSubmissionsAsync("account", 50, Ct)).ThrowsAsync(error);
        Assert.That(
            Assert.ThrowsAsync<InvalidOperationException>(() => CreateService().SynchronizeAsync(UserId, Platform, Ct)),
            Is.SameAs(error));
        Assert.That(link.LastSubmissionId, Is.EqualTo(50));

        _unit.VerifyNoOtherCalls();
    }

    [Test]
    public async Task CreatesFirstSuccessAndHandlesInitialCursor()
    {
        var link = SetupSubmissions(new[] { new SubmissionDto(51, Time, 10, SolutionStatusType.Success) });

        _solutions.Setup(
            x => x.GetByProblemIdsAsync(
                UserId,
                Platform,
                It.Is<IReadOnlyCollection<int>>(ids => ids.SequenceEqual(new[] { 10 })),
                Ct))
            .ReturnsAsync(Array.Empty<Solution>());

        _solutions.Setup(
            x => x.Add(
                It.Is<Solution>(
                    solution => solution.UserId == UserId
                        && solution.Platform == Platform
                        && solution.PlatformProblemId == 10
                        && solution.Attempts == 1
                        && solution.Status == SolutionStatusType.Success
                        && solution.FirstSuccessDate == Time),
                Ct));

        _unit.Setup(x => x.SaveChangesAsync(Ct)).ReturnsAsync(1);

        await CreateService().SynchronizeAsync(UserId, Platform, Ct).ConfigureAwait(false);

        Assert.That(link.LastSubmissionId, Is.EqualTo(51));

        _solutions.Verify(x => x.Add(It.IsAny<Solution>(), Ct), Times.Once);
        _unit.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }

    [Test]
    public void PropagatesSaveFailure()
    {
        var link = SetupSubmissions(new[] { new SubmissionDto(51, Time, 10, SolutionStatusType.Success) }, 50);

        _solutions.Setup(
            x => x.GetByProblemIdsAsync(
                UserId,
                Platform,
                It.Is<IReadOnlyCollection<int>>(ids => ids.SequenceEqual(new[] { 10 })),
                Ct))
            .ReturnsAsync(Array.Empty<Solution>());

        _solutions.Setup(x => x.Add(It.IsAny<Solution>(), Ct));

        var failure = new InvalidOperationException("save failed");

        _unit.Setup(x => x.SaveChangesAsync(Ct)).ThrowsAsync(failure);
        Assert.That(
            Assert.ThrowsAsync<InvalidOperationException>(() => CreateService().SynchronizeAsync(UserId, Platform, Ct)),
            Is.SameAs(failure));

        _unit.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
        Assert.That(link.LastSubmissionId, Is.EqualTo(51));
    }

    [Test]
    public void StopsAfterCanceledHttpResult()
    {
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;
        var link = new UserLink(UserId, Platform, "account");

        _links.Setup(x => x.GetAsync(UserId, Platform, token)).ReturnsAsync(link);

        _factory.Setup(x => x.GetPlatformClient(Platform)).Returns(_client.Object);

        _client.Setup(x => x.GetSubmissionsAsync("account", 0, token))
            .Callback(cancellation.Cancel)
                .ReturnsAsync(new[] { new SubmissionDto(1, Time, 10, SolutionStatusType.Success) });
        Assert.CatchAsync<OperationCanceledException>(() => CreateService().SynchronizeAsync(UserId, Platform, token));
        Assert.That(link.LastSubmissionId, Is.Zero);

        _solutions.VerifyNoOtherCalls();
        _unit.VerifyNoOtherCalls();
    }

    [Test]
    public void StopsApplyingRemainingSubmissionsAfterCancellationDuringAdd()
    {
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;
        var link = new UserLink(UserId, Platform, "account");

        _links.Setup(x => x.GetAsync(UserId, Platform, token)).ReturnsAsync(link);

        _factory.Setup(x => x.GetPlatformClient(Platform)).Returns(_client.Object);

        _client.Setup(x => x.GetSubmissionsAsync("account", 0, token))
            .ReturnsAsync(
                new[]
                {
                    new SubmissionDto(2, Time.AddSeconds(1), 20, SolutionStatusType.Success),
                    new SubmissionDto(1, Time, 10, SolutionStatusType.Success)
                });

        _solutions.Setup(x => x.GetByProblemIdsAsync(
            UserId,
            Platform,
            It.IsAny<IReadOnlyCollection<int>>(),
            token))
            .ReturnsAsync(Array.Empty<Solution>());

        _solutions.Setup(x => x.Add(It.Is<Solution>(solution => solution.PlatformProblemId == 10), token))
            .Callback(cancellation.Cancel);
        Assert.CatchAsync<OperationCanceledException>(() => CreateService().SynchronizeAsync(UserId, Platform, token));
        Assert.That(link.LastSubmissionId, Is.Zero);

        _solutions.Verify(
            x => x.Add(It.Is<Solution>(solution => solution.PlatformProblemId == 20), token),
            Times.Never);
        _unit.VerifyNoOtherCalls();
    }

    private void AssertSynchronizedSolutions(Solution? added, Solution existing, Solution solved)
    {
        Assert.That(added, Is.Not.Null);
        var saved = added!;
        Assert.That(saved.UserId, Is.EqualTo(UserId));
        Assert.That(saved.Platform, Is.EqualTo(Platform));
        Assert.That(saved.PlatformProblemId, Is.EqualTo(10));
        Assert.That(saved.Attempts, Is.EqualTo(2));
        Assert.That(saved.Status, Is.EqualTo(SolutionStatusType.Success));
        Assert.That(saved.FirstSuccessDate, Is.EqualTo(Time.AddSeconds(3)));
        Assert.That(existing.Attempts, Is.EqualTo(2));
        Assert.That(existing.FirstSuccessDate, Is.EqualTo(Time.AddSeconds(4)));
        Assert.That(solved.Attempts, Is.EqualTo(1));
        Assert.That(solved.FirstSuccessDate, Is.EqualTo(Time));
    }
}
