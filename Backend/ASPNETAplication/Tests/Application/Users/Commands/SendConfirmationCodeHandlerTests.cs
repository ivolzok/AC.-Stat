using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Interfaces.Services;
using Backend.Application.Users.Commands.SendConfirmationCode;
using Backend.Domain.Entities.Users;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Users.Commands;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class SendConfirmationCodeHandlerTests : HandlerTestBase
{
    private readonly Mock<IPendingRegistrationRepository> _registrationRepository = new(MockBehavior.Strict);
    private readonly Mock<IConfirmationCodeService> _confirmationCodeService = new(MockBehavior.Strict);
    private readonly Mock<IEmailService> _emailService = new(MockBehavior.Strict);
    private readonly Mock<IUnitOfWork> _unitOfWork = new(MockBehavior.Strict);

    private SendConfirmationCodeHandler CreateHandler() => new(
        _registrationRepository.Object,
        _confirmationCodeService.Object,
        _emailService.Object,
        _unitOfWork.Object);

    [Test]
    public void HandleRejectsMissingRegistration()
    {
        var request = new SendConfirmationCodeCommand(" Person@Example.com ");

        _registrationRepository.Setup(x => x.GetByEmailAsync("person@example.com", Ct))
            .ReturnsAsync((PendingRegistration?)null);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public void HandleRejectsExpiredRegistration()
    {
        var request = new SendConfirmationCodeCommand(" Person@Example.com ");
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
    public void HandleRejectsRepeatedSendWithRetryAfter()
    {
        var request = new SendConfirmationCodeCommand(" Person@Example.com ");
        var registration = new PendingRegistration("person@example.com", "hash");

        _registrationRepository.Setup(x => x.GetByEmailAsync("person@example.com", Ct))
            .ReturnsAsync(registration);
        registration.SetConfirmationCode("old-code", DateTime.UtcNow);

        var exception = RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.TooManyRequests);

        Assert.That(exception.RetryAfterSeconds, Is.InRange(1, 60));
        Assert.That(exception.Title, Is.EqualTo("Слишком частая отправка кода подтверждения"));
        Assert.That(
            exception.Message,
            Is.EqualTo($"Повторная отправка кода доступна через {exception.RetryAfterSeconds} секунд"));
        Assert.That(registration.ConfirmationCodeHash, Is.EqualTo("old-code"));
    }

    [Test]
    public async Task HandleSavesHashedCodeBeforeSendingEmail()
    {
        var request = new SendConfirmationCodeCommand(" Person@Example.com ");
        var registration = new PendingRegistration("person@example.com", "hash");

        _registrationRepository.Setup(x => x.GetByEmailAsync("person@example.com", Ct))
            .ReturnsAsync(registration);

        _confirmationCodeService.Setup(x => x.GenerateCode()).Returns(1234567);

        _confirmationCodeService.Setup(x => x.Hash(registration.Email, 1234567)).Returns("new-code-hash");

        var sequence = new MockSequence();
        _unitOfWork.InSequence(sequence).Setup(x => x.SaveChangesAsync(Ct)).ReturnsAsync(1);
        _emailService.InSequence(sequence).Setup(x => x.SendConfirmationCodeAsync(
            registration.Email,
            1234567,
            Ct))
            .Returns(Task.CompletedTask);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(registration.ConfirmationCodeHash, Is.EqualTo("new-code-hash"));
        Assert.That(registration.LastCodeSentAt, Is.Not.Null);
        Assert.That(registration.CodeExpiresAt, Is.EqualTo(registration.LastCodeSentAt!.Value.AddMinutes(10)));

        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
        _emailService.Verify(x => x.SendConfirmationCodeAsync(registration.Email, 1234567, Ct), Times.Once);
    }

}
