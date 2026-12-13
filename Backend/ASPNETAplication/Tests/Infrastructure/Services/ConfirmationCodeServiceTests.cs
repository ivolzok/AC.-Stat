using Backend.Infrastructure.Services;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;

namespace Tests.Infrastructure.Services;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class ConfirmationCodeServiceTests
{
    [Test]
    public void MatchesIndependentHmacAndCopiesKey()
    {
        var key = Enumerable.Range(0, 32).Select(x => (byte)x).ToArray();
        var service = new ConfirmationCodeService(key);
        var expected = Convert.ToBase64String(
            HMACSHA256.HashData(key, Encoding.UTF8.GetBytes("user@example.com:1234567")));
        key[0] = 255;
        Assert.That(service.Hash(" USER@EXAMPLE.COM ", 1234567), Is.EqualTo(expected));
        Assert.That(service.Verify("user@example.com", 1234567, expected), Is.True);
        Assert.That(service.Verify("other@example.com", 1234567, expected), Is.False);
        Assert.That(service.Verify("user@example.com", 1234568, expected), Is.False);
        Assert.That(new ConfirmationCodeService(key).Verify("user@example.com", 1234567, expected), Is.False);
    }

    [Test]
    public void GeneratedCodeHasSevenDigits()
    {
        var service = new ConfirmationCodeService(new byte[32]);
        for (var i = 0; i < 32; i++)
            Assert.That(service.GenerateCode(), Is.InRange(1000000, 9999999));
    }

    [TestCase("invalid!")]
    [TestCase("AA==")]
    public void RejectsMalformedHashes(string hash)
    {
        var service = new ConfirmationCodeService(new byte[32]);
        Assert.That(service.Verify("user@example.com", 1234567, hash), Is.False);
    }

    [Test]
    public void RejectsNullKey()
    {
        Assert.Throws<ArgumentNullException>(() => new ConfirmationCodeService(null!));
    }

    [Test]
    public void RejectsShortKey()
    {
        var error = Assert.Throws<ArgumentException>(() => new ConfirmationCodeService(new byte[31]));

        Assert.That(error!.Message, Does.StartWith("Secret key is too short."));
        Assert.That(error.ParamName, Is.EqualTo("key"));
    }
}
