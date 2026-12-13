using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Interfaces.Services;
using Backend.Application.Users.Commands.ConfirmRegistration;
using Backend.Domain.Entities.Users;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Users.Commands;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class ConfirmRegistrationHandlerTests : HandlerTestBase
{
    private readonly Mock<IUserRepository> _userRepository = new(MockBehavior.Strict);
    private readonly Mock<IPendingRegistrationRepository> _registrationRepository = new(MockBehavior.Strict);
    private readonly Mock<IPasswordHasher> _passwordHasher = new(MockBehavior.Strict);
    private readonly Mock<IConfirmationCodeService> _confirmationCodeService = new(MockBehavior.Strict);
    private readonly Mock<IUnitOfWork> _unitOfWork = new(MockBehavior.Strict);

    private ConfirmRegistrationHandler CreateHandler() => new(
        _userRepository.Object,
        _registrationRepository.Object,
        _passwordHasher.Object,
        _confirmationCodeService.Object,
        _unitOfWork.Object);

    [Test]
    public void HandleRejectsExistingAccount()
    {
        var request = new ConfirmRegistrationCommand(" Person@Example.com ", "password123", 1234567);

        _userRepository.Setup(x => x.ExistsByEmailAsync("person@example.com", Ct)).ReturnsAsync(true);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Conflict);
    }

    [Test]
    public void HandleRejectsMissingRegistration()
    {
        var request = new ConfirmRegistrationCommand(" Person@Example.com ", "password123", 1234567);

        _userRepository.Setup(x => x.ExistsByEmailAsync("person@example.com", Ct)).ReturnsAsync(false);

        _registrationRepository.Setup(x => x.GetByEmailAsync("person@example.com", Ct))
            .ReturnsAsync((PendingRegistration?)null);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public void HandleRejectsExpiredRegistration()
    {
        var request = new ConfirmRegistrationCommand(" Person@Example.com ", "password123", 1234567);

        _userRepository.Setup(x => x.ExistsByEmailAsync("person@example.com", Ct)).ReturnsAsync(false);

        var registration = new PendingRegistration("person@example.com", "hash");

        _registrationRepository.Setup(x => x.GetByEmailAsync("person@example.com", Ct))
            .ReturnsAsync(registration);
        TestEntities.SetProperty(
            registration,
            nameof(PendingRegistration.ExpiresAt),
            DateTime.UtcNow.AddHours(-1));

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public void HandleRejectsCodeNotSent()
    {
        var request = new ConfirmRegistrationCommand(" Person@Example.com ", "password123", 1234567);

        _userRepository.Setup(x => x.ExistsByEmailAsync("person@example.com", Ct)).ReturnsAsync(false);

        var registration = new PendingRegistration("person@example.com", "hash");

        _registrationRepository.Setup(x => x.GetByEmailAsync("person@example.com", Ct))
            .ReturnsAsync(registration);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Validation);
    }

    [Test]
    public void HandleRejectsExpiredCode()
    {
        var request = new ConfirmRegistrationCommand(" Person@Example.com ", "password123", 1234567);

        _userRepository.Setup(x => x.ExistsByEmailAsync("person@example.com", Ct)).ReturnsAsync(false);

        var registration = new PendingRegistration("person@example.com", "hash");

        _registrationRepository.Setup(x => x.GetByEmailAsync("person@example.com", Ct))
            .ReturnsAsync(registration);
        registration.SetConfirmationCode("code-hash", DateTime.UtcNow.AddMinutes(-20));

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Gone);
    }

    [TestCase(false, true)]
    [TestCase(true, false)]
    public void HandleRejectsInvalidCredentials(bool passwordValid, bool codeValid)
    {
        var request = new ConfirmRegistrationCommand(" Person@Example.com ", "password123", 1234567);

        _userRepository.Setup(x => x.ExistsByEmailAsync("person@example.com", Ct)).ReturnsAsync(false);

        var registration = new PendingRegistration("person@example.com", "hash");

        _registrationRepository.Setup(x => x.GetByEmailAsync("person@example.com", Ct))
            .ReturnsAsync(registration);
        registration.SetConfirmationCode("code-hash", DateTime.UtcNow.AddMinutes(-1));

        _passwordHasher.Setup(x => x.Verify(request.Password, registration.PasswordHash))
            .Returns(passwordValid);

        _confirmationCodeService.Setup(x => x.Verify(registration.Email, request.Code, "code-hash"))
            .Returns(codeValid);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Validation);
    }

    [Test]
    public async Task HandleCreatesUserAndRemovesPendingRegistration()
    {
        var request = new ConfirmRegistrationCommand(" Person@Example.com ", "password123", 1234567);

        var registration = ArrangeValidRegistration(request);
        User? user = null;

        _userRepository.Setup(x => x.Add(It.IsAny<User>(), Ct))
            .Callback<User, CancellationToken>((item, _) => user = item);

        _registrationRepository.Setup(x => x.Remove(registration));

        _unitOfWork.Setup(x => x.SaveChangesAsync(Ct))
            .Callback(() =>
            {
                Assert.That(user, Is.Not.Null);

                _registrationRepository.Verify(x => x.Remove(registration), Times.Once);
            })
            .ReturnsAsync(1);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(user, Is.Not.Null);
        var savedUser = user!;
        Assert.That(savedUser.Email, Is.EqualTo(registration.Email));
        Assert.That(savedUser.PasswordHash, Is.EqualTo(registration.PasswordHash));

        _userRepository.Verify(x => x.Add(It.IsAny<User>(), Ct), Times.Once);
        _registrationRepository.Verify(x => x.Remove(registration), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }

    private PendingRegistration ArrangeValidRegistration(ConfirmRegistrationCommand request)
    {
        _userRepository.Setup(x => x.ExistsByEmailAsync("person@example.com", Ct)).ReturnsAsync(false);

        var registration = new PendingRegistration("person@example.com", "hash");

        _registrationRepository.Setup(x => x.GetByEmailAsync("person@example.com", Ct))
            .ReturnsAsync(registration);
        registration.SetConfirmationCode("code-hash", DateTime.UtcNow.AddMinutes(-1));

        _passwordHasher.Setup(x => x.Verify(request.Password, registration.PasswordHash)).Returns(true);

        _confirmationCodeService.Setup(x => x.Verify(registration.Email, request.Code, "code-hash"))
            .Returns(true);

        return registration;
    }
}
