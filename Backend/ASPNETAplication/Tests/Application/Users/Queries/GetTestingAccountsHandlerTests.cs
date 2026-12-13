using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Users.DTOs;
using Backend.Application.Users.Queries.GetTestingAccounts;
using Backend.Domain.Entities.Users;
using Backend.Domain.Enums;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Users.Queries;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class GetTestingAccountsHandlerTests : HandlerTestBase
{
    private readonly Mock<IUserRepository> _userRepository = new(MockBehavior.Strict);
    private readonly Mock<IUserLinkRepository> _userLinkRepository = new(MockBehavior.Strict);

    private GetTestingAccountsHandler CreateHandler() => new(_userRepository.Object, _userLinkRepository.Object);

    [Test]
    public void HandleRejectsMissingUser()
    {
        var request = new GetTestingAccountsQuery(11);

        _userRepository.Setup(x => x.ExistsByIdAsync(request.CurrentUserId, Ct)).ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Unauthorized);
    }

    [Test]
    public async Task HandleMapsTestingAccounts()
    {
        var request = new GetTestingAccountsQuery(11);

        _userRepository.Setup(x => x.ExistsByIdAsync(request.CurrentUserId, Ct)).ReturnsAsync(true);

        var links = new[]
        {
            new UserLink(11, PlatformType.Timus, "https://acm.timus.ru/author.aspx?id=42"),
            new UserLink(11, PlatformType.Acmp, "https://acmp.ru/?main=user&id=17")
        };

        _userLinkRepository.Setup(x => x.GetByUserIdAsync(request.CurrentUserId, Ct)).ReturnsAsync(links);

        var result = await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(
            result,
            Is.EqualTo(new[]
        {
            new TestingAccountDto("timus", links[0].AccountLink),
            new TestingAccountDto("acmp", links[1].AccountLink)
        }));
    }

}
