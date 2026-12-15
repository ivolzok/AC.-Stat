using Backend.Infrastructure.Services;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using NUnit.Framework;

namespace Tests.Infrastructure.Services;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class JwtTokenServiceTests
{
    [Test]
    public void CreatesSignedTokenWithExpectedClaims()
    {
        var key = Enumerable.Range(0, 32).Select(x => (byte)x).ToArray();
        var service = new JwtTokenService(key, "issuer", "audience", 24);
        var before = DateTime.UtcNow;
        var token = service.GenerateToken(42);
        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(token);
        Assert.That(jwt.Subject, Is.EqualTo("42"));
        Assert.That(jwt.Issuer, Is.EqualTo("issuer"));
        Assert.That(jwt.Audiences, Is.EqualTo(new[] { "audience" }));
        Assert.That(jwt.Header.Alg, Is.EqualTo("HS256"));
        Assert.That(jwt.ValidTo, Is.InRange(before.AddHours(24).AddSeconds(-1), DateTime.UtcNow.AddHours(24)));
        Assert.That(jwt.Payload.IssuedAt, Is.InRange(before.AddSeconds(-1), DateTime.UtcNow));
        var parameters = new TokenValidationParameters
        {
            ValidIssuer = "issuer",
            ValidAudience = "audience",
            IssuerSigningKey = new SymmetricSecurityKey(key),
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true
        };
        Assert.That(handler.ValidateToken(token, parameters, out _), Is.Not.Null);
        parameters.IssuerSigningKey = new SymmetricSecurityKey(new byte[32]);
        Assert.Catch<SecurityTokenException>(() => handler.ValidateToken(token, parameters, out _));
    }

    [Test]
    public void RejectsNullKey()
    {
        Assert.Throws<ArgumentNullException>(() => new JwtTokenService(null!, "issuer", "audience", 1));
    }

    [Test]
    public void RejectsShortKey()
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new JwtTokenService(new byte[31], "issuer", "audience", 1))!.Message,
            Does.StartWith("Secret key is too short."));
    }

    [TestCase(0)]
    public void RejectsInvalidLifetime(int hours)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new JwtTokenService(
            new byte[32],
            "issuer",
            "audience",
            hours));
    }

    [TestCase(0)]
    public void RejectsInvalidUser(int id)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new JwtTokenService(new byte[32], "issuer", "audience", 1).GenerateToken(id));
    }

    [TestCase(" ", "audience")]
    [TestCase("issuer", " ")]
    public void RejectsBlankIssuerOrAudience(string issuer, string audience)
    {
        Assert.Throws<ArgumentException>(() => new JwtTokenService(new byte[32], issuer, audience, 1));
    }
}
