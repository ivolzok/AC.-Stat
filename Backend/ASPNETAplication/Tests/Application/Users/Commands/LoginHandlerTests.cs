using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Interfaces.Services;
using Backend.Application.Users.Commands.Login;
using Backend.Domain.Entities.Users;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Users.Commands;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class LoginHandlerTests : HandlerTestBase
{
    private readonly Mock<IUserRepository> _userRepository = new(MockBehavior.Strict);
    private readonly Mock<IPasswordHasher> _passwordHasher = new(MockBehavior.Strict);
    private readonly Mock<IJwtTokenService> _jwtTokenService = new(MockBehavior.Strict);
    private readonly Mock<IUnitOfWork> _unitOfWork = new(MockBehavior.Strict);

    private LoginHandler CreateHandler() => new(
        _userRepository.Object,
        _passwordHasher.Object,
        _jwtTokenService.Object,
        _unitOfWork.Object);

    [Test]
    public void HandleRejectsUnknownUser()
    {
        var request = new LoginCommand(" Person@Example.com ", "password123");

        _userRepository.Setup(x => x.GetByEmailAsync("person@example.com", Ct)).ReturnsAsync((User?)null);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Unauthorized);
    }

    [Test]
    public void HandleRejectsWrongPassword()
    {
        var request = new LoginCommand(" Person@Example.com ", "password123");
        var user = TestEntities.WithId(new User("person@example.com", "hash"), 11);

        _userRepository.Setup(x => x.GetByEmailAsync("person@example.com", Ct)).ReturnsAsync(user);

        _passwordHasher.Setup(x => x.Verify(request.Password, user.PasswordHash)).Returns(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Unauthorized);
    }

    [Test]
    public async Task HandleUpdatesActivityAndReturnsToken()
    {
        var request = new LoginCommand(" Person@Example.com ", "password123");
        var user = TestEntities.WithId(new User("person@example.com", "hash"), 11);

        _userRepository.Setup(x => x.GetByEmailAsync("person@example.com", Ct)).ReturnsAsync(user);
        TestEntities.SetProperty(user, nameof(User.LastActivityDate), DateTime.UtcNow.AddDays(-1));
        var before = DateTime.UtcNow;

        _passwordHasher.Setup(x => x.Verify(request.Password, user.PasswordHash)).Returns(true);

        _unitOfWork.Setup(x => x.SaveChangesAsync(Ct))
            .Callback(() =>
            {
                Assert.That(user.LastActivityDate, Is.InRange(before, DateTime.UtcNow));
            })
            .ReturnsAsync(1);

        _jwtTokenService.Setup(x => x.GenerateToken(user.Id)).Returns("jwt-token");

        var result = await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(user.LastActivityDate, Is.InRange(before, DateTime.UtcNow));
        Assert.That(result.Token, Is.EqualTo("jwt-token"));
        Assert.That(result.Message, Is.EqualTo("Успешный вход"));

        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
        _jwtTokenService.Verify(x => x.GenerateToken(user.Id), Times.Once);
    }

}
