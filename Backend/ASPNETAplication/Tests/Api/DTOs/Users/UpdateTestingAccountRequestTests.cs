using Backend.Api.DTOs.Users;
using System.ComponentModel.DataAnnotations;
using NUnit.Framework;

namespace Tests.Api.DTOs.Users;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class UpdateTestingAccountRequestTests
{
    [Test]
    public void AcceptsPopulatedFields()
    {
        var request = new UpdateTestingAccountRequest
        {
            Platform = "Timus",
            Link = "https://example.test"
        };
        var errors = new List<ValidationResult>();
        Assert.That(Validator.TryValidateObject(request, new ValidationContext(request), errors, true), Is.True);
    }

    [Test]
    public void RejectsMissingFields()
    {
        var request = new UpdateTestingAccountRequest();
        var errors = new List<ValidationResult>();
        Assert.That(
            Validator.TryValidateObject(request, new ValidationContext(request), errors, true),
            Is.False);
        Assert.That(errors.SelectMany(x => x.MemberNames), Is.EquivalentTo(new[] { "Platform", "Link" }));
    }
}
