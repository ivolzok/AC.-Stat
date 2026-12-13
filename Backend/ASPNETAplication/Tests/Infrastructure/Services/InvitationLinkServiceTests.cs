using Backend.Infrastructure.Services;
using NUnit.Framework;

namespace Tests.Infrastructure.Services;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class InvitationLinkServiceTests
{
    [TestCase("https://acstats.online")]
    [TestCase("https://acstats.online/")]
    public void BuildsAndParsesExactLink(string address)
    {
        var service = new InvitationLinkService(address);
        var token = new string('a', 60) + "09ef";
        var link = service.BuildLink(token);
        Assert.That(link, Is.EqualTo("https://acstats.online/groups/join?invitation=" + token));
        Assert.That(service.TryGetToken(link, out var actual), Is.True);
        Assert.That(actual, Is.EqualTo(token));
    }

    [TestCase("relative")]
    [TestCase("ftp://acstats.online")]
    [TestCase("https://user@acstats.online")]
    [TestCase("https://acstats.online?q=1")]
    public void RejectsInvalidFrontendAddress(string address)
    {
        var error = Assert.Throws<ArgumentException>(() => new InvitationLinkService(address));

        Assert.That(error!.Message, Does.StartWith("Invalid Frontend address."));
        Assert.That(error.ParamName, Is.EqualTo("address"));
    }

    [TestCase('a', 63)]
    [TestCase('a', 65)]
    [TestCase('A', 64)]
    [TestCase('g', 64)]
    public void RejectsInvalidToken(char character, int length)
    {
        var service = new InvitationLinkService("https://acstats.online");
        var token = new string(character, length);

        var error = Assert.Throws<ArgumentException>(() => service.BuildLink(token));

        Assert.That(error!.Message, Does.StartWith("Invalid invitation token."));
        Assert.That(error.ParamName, Is.EqualTo("token"));
        Assert.That(
            service.TryGetToken("https://acstats.online/groups/join?invitation=" + token, out var actual),
            Is.False);
        Assert.That(actual, Is.Empty);
    }

    [TestCase(null)]
    [TestCase("https://other.example/groups/join?invitation=abc")]
    public void RejectsWrongPrefix(string? link)
    {
        var service = new InvitationLinkService("https://acstats.online");
        Assert.That(service.TryGetToken(link, out var token), Is.False);
        Assert.That(token, Is.Empty);
    }

    [Test]
    public void SupportsHttpAndRejectsMixedInvalidToken()
    {
        var service = new InvitationLinkService("http://localhost:5173");
        var token = new string('a', 63) + "g";
        Assert.That(
            service.BuildLink(new string('f', 64)),
            Is.EqualTo("http://localhost:5173/groups/join?invitation=" + new string('f', 64)));
        Assert.Throws<ArgumentException>(() => service.BuildLink(token));
        Assert.That(
            service.TryGetToken("http://localhost:5173/groups/join?invitation=" + token, out var actual),
            Is.False);
        Assert.That(actual, Is.Empty);
    }
}
