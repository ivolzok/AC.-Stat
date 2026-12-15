using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Interfaces.Services;
using Backend.Application.Users.Commands.Register;
using Backend.Domain.Entities.Users;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Users.Commands;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class RegisterHandlerTests : HandlerTestBase
{
    private readonly Mock<IUserRepository> _userRepository = new(MockBehavior.Strict);
    private readonly Mock<IPendingRegistrationRepository> _registrationRepository = new(MockBehavior.Strict);
    private readonly Mock<IPasswordHasher> _passwordHasher = new(MockBehavior.Strict);
    private readonly Mock<IUnitOfWork> _unitOfWork = new(MockBehavior.Strict);

    private RegisterHandler CreateHandler() => new(
        _userRepository.Object,
        _registrationRepository.Object,
        _passwordHasher.Object,
        _unitOfWork.Object);

    [Test]
    public void HandleRejectsExistingAccount()
    {
        var request = new RegisterCommand(" Person@Example.com ", "password123");

        _userRepository.Setup(x => x.ExistsByEmailAsync("person@example.com", Ct)).ReturnsAsync(true);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Conflict);
    }

    [Test]
    public async Task HandleCreatesPendingRegistrationWithHashedPassword()
    {
        var request = new RegisterCommand(" Person@Example.com ", "password123");

        _userRepository.Setup(x => x.ExistsByEmailAsync("person@example.com", Ct)).ReturnsAsync(false);

        _passwordHasher.Setup(x => x.Hash(request.Password)).Returns("new-hash");

        _registrationRepository.Setup(x => x.GetByEmailAsync("person@example.com", Ct))
            .ReturnsAsync((PendingRegistration?)null);
        PendingRegistration? registration = null;

        _registrationRepository.Setup(x => x.Add(It.IsAny<PendingRegistration>(), Ct))
            .Callback<PendingRegistration, CancellationToken>((item, _) => registration = item);

        _unitOfWork.Setup(x => x.SaveChangesAsync(Ct)).ReturnsAsync(1);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(registration, Is.Not.Null);
        var savedRegistration = registration!;
        Assert.That(savedRegistration.Email, Is.EqualTo("person@example.com"));
        Assert.That(savedRegistration.PasswordHash, Is.EqualTo("new-hash"));
        Assert.That(savedRegistration.ConfirmationCodeHash, Is.Null);

        _registrationRepository.Verify(x => x.Add(It.IsAny<PendingRegistration>(), Ct), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }

    [Test]
    public async Task HandleRestartsPendingRegistrationAndInvalidatesCode()
    {
        var request = new RegisterCommand(" Person@Example.com ", "password123");

        _userRepository.Setup(x => x.ExistsByEmailAsync("person@example.com", Ct)).ReturnsAsync(false);

        _passwordHasher.Setup(x => x.Hash(request.Password)).Returns("new-hash");

        var registration = new PendingRegistration("person@example.com", "old-hash");
        registration.SetConfirmationCode("old-code", DateTime.UtcNow.AddMinutes(-1));

        _registrationRepository.Setup(x => x.GetByEmailAsync("person@example.com", Ct))
            .ReturnsAsync(registration);

        _unitOfWork.Setup(x => x.SaveChangesAsync(Ct)).ReturnsAsync(1);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(registration.PasswordHash, Is.EqualTo("new-hash"));
        Assert.That(registration.ConfirmationCodeHash, Is.Null);
        Assert.That(registration.CodeExpiresAt, Is.Null);
        Assert.That(registration.ExpiresAt, Is.GreaterThan(DateTime.UtcNow));

        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }

}
