using Backend.Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace Tests.Infrastructure.Services;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class EmailServiceTests
{
    private static EmailSettings Settings() => new()
    {
        Host = "smtp.example.test",
        Port = 465,
        Username = "test",
        Password = "not-a-real-password",
        SenderEmail = "sender@example.test",
        SenderName = "Test Sender"
    };

    [Test]
    public void CreatesCorrectConfirmationMessage()
    {
        var service = new EmailService(Settings(), NullLogger<EmailService>.Instance);
        using var message = service.CreateConfirmationMessage("recipient@example.test", 1234567);
        Assert.That(message.From.Mailboxes.Single().Address, Is.EqualTo("sender@example.test"));
        Assert.That(message.From.Mailboxes.Single().Name, Is.EqualTo("Test Sender"));
        Assert.That(message.To.Mailboxes.Single().Address, Is.EqualTo("recipient@example.test"));
        Assert.That(message.Subject, Is.EqualTo("AC Stats — подтверждение регистрации"));
        Assert.That(
            message.TextBody!.Replace("\r\n", "\n", StringComparison.Ordinal),
            Is.EqualTo("Здравствуйте!\n\nВаш код подтверждения регистрации: 1234567"));
    }

    [Test]
    public void HonorsCancellationBeforeNetwork()
    {
        var service = new EmailService(Settings(), NullLogger<EmailService>.Instance);
        Assert.CatchAsync<OperationCanceledException>(
            () => service.SendConfirmationCodeAsync(
                "recipient@example.test",
                1234567,
                new CancellationToken(true)));
    }

    [Test]
    public void RejectsMissingSettings()
    {
        Assert.Throws<ArgumentNullException>(() => new EmailService(null!, NullLogger<EmailService>.Instance));
    }

}
