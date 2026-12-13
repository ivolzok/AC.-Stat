using Backend.Api.Extensions;
using Backend.Application.Exceptions;
using System.Security.Claims;
using NUnit.Framework;

namespace Tests.Api.Extensions;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class ClaimsPrincipalExtensionsTests
{
    [Test]
    public void ReadsSubject()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("sub", "42") }));
        Assert.That(user.GetCurrentUserId(), Is.EqualTo(42));
    }

    [TestCase(null)]
    [TestCase("invalid")]
    [TestCase("0")]
    [TestCase("2147483648")]
    public void RejectsMissingOrInvalidSubject(string? value)
    {
        var user = new ClaimsPrincipal(
            new ClaimsIdentity(value is null ? Array.Empty<Claim>() : new[] { new Claim("sub", value) }));

        var error = Assert.Throws<RequestException>(() => user.GetCurrentUserId());

        Assert.That(error!.Error, Is.EqualTo(RequestError.Unauthorized));
        Assert.That(error.Message, Is.EqualTo("Требуется авторизация"));
    }
}
