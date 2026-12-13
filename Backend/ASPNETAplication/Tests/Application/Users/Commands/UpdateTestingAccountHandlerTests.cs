using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Solutions;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Users.Commands.UpdateTestingAccount;
using Backend.Domain.Entities.Solutions;
using Backend.Domain.Entities.Users;
using Backend.Domain.Enums;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Users.Commands;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class UpdateTestingAccountHandlerTests : HandlerTestBase
{
    private readonly Mock<IUserRepository> _userRepository = new(MockBehavior.Strict);
    private readonly Mock<IUserLinkRepository> _userLinkRepository = new(MockBehavior.Strict);
    private readonly Mock<ISolutionRepository> _solutionRepository = new(MockBehavior.Strict);
    private readonly Mock<IUnitOfWork> _unitOfWork = new(MockBehavior.Strict);

    private UpdateTestingAccountHandler CreateHandler() => new(
        _userRepository.Object,
        _userLinkRepository.Object,
        _solutionRepository.Object,
        _unitOfWork.Object);

    [Test]
    public void HandleRejectsMissingUser()
    {
        var request = new UpdateTestingAccountCommand(11, " TIMUS ", " https://acm.timus.ru/author.aspx?id=42 ");

        _userRepository.Setup(x => x.GetByIdAsync(request.CurrentUserId, Ct)).ReturnsAsync((User?)null);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Unauthorized);
    }

    [TestCase(
        " TIMUS ",
        PlatformType.Timus,
        " https://acm.timus.ru/author.aspx?id=42 ",
        "https://acm.timus.ru/author.aspx?id=42")]
    [TestCase(
        " AcMp ",
        PlatformType.Acmp,
        " https://acmp.ru/index.asp?main=user&id=42 ",
        "https://acmp.ru/?main=user&id=42")]
    public async Task HandleCreatesTestingAccount(
        string platformName,
        PlatformType platform,
        string inputLink,
        string expectedLink)
    {
        var request = new UpdateTestingAccountCommand(11, platformName, inputLink);

        _userRepository.Setup(x => x.GetByIdAsync(request.CurrentUserId, Ct))
            .ReturnsAsync(new User("person@example.com", "hash"));

        _userLinkRepository.Setup(x => x.GetAsync(request.CurrentUserId, platform, Ct))
            .ReturnsAsync((UserLink?)null);
        UserLink? link = null;

        _userLinkRepository.Setup(x => x.Add(It.IsAny<UserLink>(), Ct))
            .Callback<UserLink, CancellationToken>((item, _) => link = item);

        _unitOfWork.Setup(x => x.SaveChangesAsync(Ct)).ReturnsAsync(1);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(link, Is.Not.Null);
        var savedLink = link!;
        Assert.That(savedLink.UserId, Is.EqualTo(request.CurrentUserId));
        Assert.That(savedLink.Platform, Is.EqualTo(platform));
        Assert.That(savedLink.AccountLink, Is.EqualTo(expectedLink));
        Assert.That(savedLink.LastSubmissionId, Is.Zero);

        _userLinkRepository.Verify(x => x.Add(It.IsAny<UserLink>(), Ct), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }

    [TestCase(
        " TIMUS ",
        PlatformType.Timus,
        " https://acm.timus.ru/author.aspx?id=42 ",
        "https://acm.timus.ru/author.aspx?id=42")]
    [TestCase(
        " AcMp ",
        PlatformType.Acmp,
        " https://acmp.ru/index.asp?main=user&id=42 ",
        "https://acmp.ru/?main=user&id=42")]
    public async Task HandleDoesNotSaveOrResetUnchangedLink(
        string platformName,
        PlatformType platform,
        string inputLink,
        string expectedLink)
    {
        var request = new UpdateTestingAccountCommand(11, platformName, inputLink);

        _userRepository.Setup(x => x.GetByIdAsync(request.CurrentUserId, Ct))
            .ReturnsAsync(new User("person@example.com", "hash"));

        var link = new UserLink(11, platform, expectedLink);
        link.UpdateLastSubmissionId(100);

        _userLinkRepository.Setup(x => x.GetAsync(request.CurrentUserId, platform, Ct)).ReturnsAsync(link);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(link.AccountLink, Is.EqualTo(expectedLink));
        Assert.That(link.LastSubmissionId, Is.EqualTo(100));

        _solutionRepository.VerifyNoOtherCalls();
        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Never);
    }

    [TestCase(
        " TIMUS ",
        PlatformType.Timus,
        " https://acm.timus.ru/author.aspx?id=42 ",
        "https://acm.timus.ru/author.aspx?id=42",
        "https://acm.timus.ru/author.aspx?id=17")]
    [TestCase(
        " AcMp ",
        PlatformType.Acmp,
        " https://acmp.ru/index.asp?main=user&id=42 ",
        "https://acmp.ru/?main=user&id=42",
        "https://acmp.ru/?main=user&id=17")]
    public async Task HandleRemovesOldSolutionsAndResetsCursorOnLinkChange(
        string platformName,
        PlatformType platform,
        string inputLink,
        string expectedLink,
        string previousLink)
    {
        var request = new UpdateTestingAccountCommand(11, platformName, inputLink);

        _userRepository.Setup(x => x.GetByIdAsync(request.CurrentUserId, Ct))
            .ReturnsAsync(new User("person@example.com", "hash"));

        var link = new UserLink(11, platform, previousLink);
        link.UpdateLastSubmissionId(100);

        _userLinkRepository.Setup(x => x.GetAsync(request.CurrentUserId, platform, Ct)).ReturnsAsync(link);

        var first = new Solution(11, platform, 41, SolutionStatusType.Success, TestEntities.Start);
        var second = new Solution(11, platform, 42, SolutionStatusType.Success, TestEntities.Start);

        _solutionRepository.Setup(x => x.GetByUserAndPlatformAsync(request.CurrentUserId, platform, Ct))
            .ReturnsAsync(new[] { first, second });

        _solutionRepository.Setup(x => x.Remove(first));

        _solutionRepository.Setup(x => x.Remove(second));

        _unitOfWork.Setup(x => x.SaveChangesAsync(Ct))
            .Callback(() =>
            {
                Assert.That(link.LastSubmissionId, Is.Zero);

                _solutionRepository.Verify(x => x.Remove(first), Times.Once);
                _solutionRepository.Verify(x => x.Remove(second), Times.Once);
            })
            .ReturnsAsync(1);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(link.AccountLink, Is.EqualTo(expectedLink));
        Assert.That(link.LastSubmissionId, Is.Zero);

        _solutionRepository.Verify(x => x.Remove(first), Times.Once);
        _solutionRepository.Verify(x => x.Remove(second), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }

    [TestCase("https://example.com")]
    [TestCase(null)]
    public void HandleValidatesAccountLinkBeforeUpdatingUser(string? link)
    {
        var request = new UpdateTestingAccountCommand(11, "timus", link!);

        RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.Validation,
            "link");
    }

    [Test]
    public void HandleStopsRemovingSolutionsWhenCancelled()
    {
        using var cancellation = new CancellationTokenSource();
        var ct = cancellation.Token;
        var request = new UpdateTestingAccountCommand(11, "timus", "https://acm.timus.ru/author.aspx?id=42");
        var link = new UserLink(11, PlatformType.Timus, "https://acm.timus.ru/author.aspx?id=17");
        link.UpdateLastSubmissionId(100);
        var first = new Solution(11, PlatformType.Timus, 41, SolutionStatusType.Success, TestEntities.Start);
        var second = new Solution(11, PlatformType.Timus, 42, SolutionStatusType.Success, TestEntities.Start);

        _userRepository.Setup(x => x.GetByIdAsync(request.CurrentUserId, ct))
            .ReturnsAsync(new User("person@example.com", "hash"));

        _userLinkRepository.Setup(x => x.GetAsync(request.CurrentUserId, PlatformType.Timus, ct))
            .ReturnsAsync(link);

        _solutionRepository.Setup(x => x.GetByUserAndPlatformAsync(
            request.CurrentUserId,
            PlatformType.Timus,
            ct))
            .ReturnsAsync(new[] { first, second });

        _solutionRepository.Setup(x => x.Remove(first)).Callback(() => cancellation.Cancel());

        var exception = Assert.CatchAsync<OperationCanceledException>(() => CreateHandler().Handle(request, ct));

        Assert.That(exception!.CancellationToken, Is.EqualTo(ct));
        Assert.That(link.AccountLink, Is.EqualTo("https://acm.timus.ru/author.aspx?id=17"));
        Assert.That(link.LastSubmissionId, Is.EqualTo(100));

        _solutionRepository.Verify(x => x.Remove(first), Times.Once);
        _solutionRepository.Verify(x => x.Remove(second), Times.Never);
        _unitOfWork.Verify(x => x.SaveChangesAsync(ct), Times.Never);
    }
}
