using Backend.Domain.Entities.Users;
using Backend.Domain.Enums;
using NUnit.Framework;

namespace Tests.Domain.Entities.Users;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class UserLinkTests
{
    [Test]
    public void UpdatesCursorAndResetsOnlyForChangedLink()
    {
        var link = new UserLink(7, PlatformType.Acmp, " account ");
        Assert.That(link.UserId, Is.EqualTo(7));
        Assert.That(link.Platform, Is.EqualTo(PlatformType.Acmp));
        Assert.That(link.AccountLink, Is.EqualTo("account"));
        Assert.That(link.LastSubmissionId, Is.Zero);
        link.UpdateLastSubmissionId(10);
        link.ChangeAccountLink(" account ");
        Assert.That(link.LastSubmissionId, Is.EqualTo(10));
        link.UpdateLastSubmissionId(2);
        Assert.That(link.LastSubmissionId, Is.EqualTo(2));
        link.ChangeAccountLink(" other ");
        Assert.That(link.AccountLink, Is.EqualTo("other"));
        Assert.That(link.LastSubmissionId, Is.Zero);
        Assert.That(
            Assert.Throws<ArgumentException>(() => link.UpdateLastSubmissionId(-1))!.Message,
            Is.EqualTo("Solution id must be positive"));
        Assert.That(
            Assert.Throws<ArgumentException>(() => link.ChangeAccountLink(" "))!.Message,
            Is.EqualTo("Account link must be specified"));
    }

    [TestCase(0, 0, "link", "User id must be positive")]
    [TestCase(1, 2, "link", "Invalid platform")]
    [TestCase(1, 0, null, "Account link must be specified")]
    public void RejectsInvalidFields(int user, int platform, string? link, string expectedMessage)
    {
        Assert.That(
            Assert.Throws<ArgumentException>(() => new UserLink(user, (PlatformType)platform, link!))!.Message,
            Is.EqualTo(expectedMessage));
    }
}
