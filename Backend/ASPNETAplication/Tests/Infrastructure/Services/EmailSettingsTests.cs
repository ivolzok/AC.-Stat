using Backend.Infrastructure.Services;
using NUnit.Framework;

namespace Tests.Infrastructure.Services;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class EmailSettingsTests
{
    [Test]
    public void DefaultSettingsUseSslAndProductName()
    {
        var settings = new EmailSettings
        {
            Host = "localhost",
            Port = 465,
            Username = "test",
            Password = "test",
            SenderEmail = "sender@example.test"
        };
        Assert.That(settings.SenderName, Is.EqualTo("AC Stats"));
        Assert.That(settings.UseSslOnConnect, Is.True);
    }
}
