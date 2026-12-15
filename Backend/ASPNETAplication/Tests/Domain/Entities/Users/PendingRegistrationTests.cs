using Backend.Domain.Entities.Users;
using Backend.Domain.Enums;
using NUnit.Framework;

namespace Tests.Domain.Entities.Users;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class PendingRegistrationTests
{
    [Test]
    public void ChecksExpiryAndResendBoundaries()
    {
        var before = DateTime.UtcNow;
        var pending = new PendingRegistration("email", "hash");
        Assert.That(pending.Email, Is.EqualTo("email"));
        Assert.That(pending.PasswordHash, Is.EqualTo("hash"));
        Assert.That(pending.ExpiresAt, Is.InRange(before.AddHours(24), DateTime.UtcNow.AddHours(24)));
        Assert.That(pending.IsExpired(pending.ExpiresAt.AddTicks(-1)), Is.False);
        Assert.That(pending.IsExpired(pending.ExpiresAt), Is.True);
        Assert.That(pending.CanSendCode(pending.ExpiresAt), Is.False);
        var now = pending.ExpiresAt.AddHours(-1);
        Assert.That(pending.CanSendCode(now), Is.True);
        Assert.That(pending.IsCodeExpired(now), Is.False);
        pending.SetConfirmationCode("code", now);
        Assert.That(pending.ConfirmationCodeHash, Is.EqualTo("code"));
        Assert.That(pending.LastCodeSentAt, Is.EqualTo(now));
        Assert.That(pending.CodeExpiresAt, Is.EqualTo(now.AddMinutes(10)));
        Assert.That(pending.CanSendCode(now.AddSeconds(60).AddTicks(-1)), Is.False);
        Assert.That(pending.CanSendCode(now.AddSeconds(60)), Is.True);
        Assert.That(pending.IsCodeExpired(now.AddMinutes(10).AddTicks(-1)), Is.False);
        Assert.That(pending.IsCodeExpired(now.AddMinutes(10)), Is.True);
        Assert.That(
            Assert.Throws<InvalidOperationException>(() => pending.SetConfirmationCode("new", now))!.Message,
            Is.EqualTo("Cannot send confirmation code"));
        pending.SetConfirmationCode("new", now.AddSeconds(60));
        Assert.That(pending.ConfirmationCodeHash, Is.EqualTo("new"));
    }

    [Test]
    public void RestartClearsCodeButPreservesResendLimit()
    {
        var pending = new PendingRegistration("email", "hash");
        var now = DateTime.UtcNow;
        pending.SetConfirmationCode("code", now);
        pending.Restart("new hash");
        Assert.That(pending.PasswordHash, Is.EqualTo("new hash"));
        Assert.That(pending.ConfirmationCodeHash, Is.Null);
        Assert.That(pending.CodeExpiresAt, Is.Null);
        Assert.That(pending.LastCodeSentAt, Is.EqualTo(now));
        Assert.That(pending.CanSendCode(now), Is.False);
    }

    [TestCase(null, "hash", "Email cannot be empty")]
    [TestCase("email", null, "Password hash cannot be empty")]
    public void RejectsInvalidCredentials(string? email, string? hash, string expectedMessage)
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new PendingRegistration(email!, hash!))!.Message,
            Is.EqualTo(expectedMessage));
    }

    [Test]
    public void RejectsBlankCode()
    {
        var pending = new PendingRegistration("email", "hash");
        Assert.That(
            Assert.Throws<ArgumentException>(() => pending.SetConfirmationCode(" ", DateTime.UtcNow))!.Message,
            Is.EqualTo("Code hash cannot be empty"));
    }

    [Test]
    public void RejectedRestartAndExpiredCodeSendLeavePreviousStateUnchanged()
    {
        var pending = new PendingRegistration("email", "hash");
        var expiry = pending.ExpiresAt;
        var sentAt = expiry.AddHours(-1);
        pending.SetConfirmationCode("old code", sentAt);
        Assert.That(
            Assert.Throws<ArgumentException>(() => pending.Restart(" "))!.Message,
            Is.EqualTo("Password hash cannot be empty"));
        Assert.That(
            Assert.Throws<InvalidOperationException>(() => pending.SetConfirmationCode("new code", expiry))!.Message,
            Is.EqualTo("Cannot send confirmation code"));
        Assert.That(pending.PasswordHash, Is.EqualTo("hash"));
        Assert.That(pending.ConfirmationCodeHash, Is.EqualTo("old code"));
        Assert.That(pending.LastCodeSentAt, Is.EqualTo(sentAt));
        Assert.That(pending.CodeExpiresAt, Is.EqualTo(sentAt.AddMinutes(10)));
        Assert.That(pending.ExpiresAt, Is.EqualTo(expiry));
    }
}
