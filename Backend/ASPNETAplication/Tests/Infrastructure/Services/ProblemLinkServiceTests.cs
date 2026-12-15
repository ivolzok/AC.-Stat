using Backend.Infrastructure.Services;
using Backend.Domain.Enums;
using NUnit.Framework;

namespace Tests.Infrastructure.Services;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class ProblemLinkServiceTests
{
    [TestCase("https://acm.timus.ru/problem.aspx?num=1000", PlatformType.Timus, 1000)]
    [TestCase("https://acm.timus.ru/problem.aspx?num=1&locale=en", PlatformType.Timus, 1)]
    [TestCase("http://acm.timus.ru/problem.aspx?space=1&num=1&locale=ru", PlatformType.Timus, 1)]
    [TestCase("https://acmp.ru/index.asp?main=task&id_task=42", PlatformType.Acmp, 42)]
    [TestCase("https://acmp.ru/?id_task=7&main=task", PlatformType.Acmp, 7)]
    public void ParsesSupportedLinks(string link, PlatformType expectedPlatform, int expectedId)
    {
        var service = new ProblemLinkService();
        Assert.That(service.TryParse(link, out var platform, out var id), Is.True);
        Assert.That(platform, Is.EqualTo(expectedPlatform));
        Assert.That(id, Is.EqualTo(expectedId));
    }

    [TestCase(null)]
    [TestCase("relative")]
    [TestCase("ftp://acmp.ru/index.asp?main=task&id_task=1")]
    [TestCase("https://acmp.ru:444/index.asp?main=task&id_task=1")]
    [TestCase("https://u@acmp.ru/index.asp?main=task&id_task=1")]
    [TestCase("https://acmp.ru/index.asp?main=task&id_task=1#x")]
    [TestCase("https://acmp.ru.evil.example/index.asp?main=task&id_task=1")]
    [TestCase("https://acmp.ru/wrong?main=task&id_task=1")]
    [TestCase("https://acmp.ru/index.asp?main=bad&id_task=1")]
    [TestCase("https://acmp.ru/index.asp?id_task=1")]
    [TestCase("https://acmp.ru/index.asp?main=task&id_task=0")]
    [TestCase("https://acmp.ru/index.asp?main=task&id_task=2147483648")]
    [TestCase("https://acmp.ru/index.asp?main=task&id_task=1&id_task=2")]
    [TestCase("https://acmp.ru/index.asp?main=task&id_task=1&extra=1")]
    [TestCase("https://acm.timus.ru/problem.aspx?num=1&space=2")]
    [TestCase("https://acm.timus.ru/problem.aspx?num=1&locale=xx")]
    [TestCase("https://acm.timus.ru/problem.aspx?num=1&num=2")]
    [TestCase("https://acm.timus.ru/problem.aspx?num=1&other=1")]
    [TestCase("https://acm.timus.ru/problem.aspx?num=abc")]
    [TestCase("https://acmp.ru/index.asp?main=task&id_task=%201")]
    public void RejectsUnsupportedLinks(string? link)
    {
        var service = new ProblemLinkService();
        Assert.That(service.TryParse(link, out _, out _), Is.False);
    }

    [TestCase("https://acm.timus.ru/problem.aspx?num=42%00")]
    [TestCase("https://acmp.ru/index.asp?main=task&id_task=42%00")]
    public void RejectsIdentifiersContainingEncodedNullCharacter(string link)
    {
        var service = new ProblemLinkService();

        var result = service.TryParse(link, out _, out var id);

        Assert.That(result, Is.False);
        Assert.That(id, Is.Zero);
    }
}
