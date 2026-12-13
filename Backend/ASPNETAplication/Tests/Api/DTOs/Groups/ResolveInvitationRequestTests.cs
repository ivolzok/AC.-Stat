using Backend.Api.DTOs.Groups;
using System.ComponentModel.DataAnnotations;
using NUnit.Framework;

namespace Tests.Api.DTOs.Groups;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class ResolveInvitationRequestTests
{
    [Test]
    public void AcceptsPopulatedFields()
    {
        var request = new ResolveInvitationRequest
        {
            Link = "https://example.test"
        };
        var errors = new List<ValidationResult>();
        Assert.That(Validator.TryValidateObject(request, new ValidationContext(request), errors, true), Is.True);
    }

    [Test]
    public void RejectsMissingFields()
    {
        var request = new ResolveInvitationRequest();
        var errors = new List<ValidationResult>();
        Assert.That(
            Validator.TryValidateObject(request, new ValidationContext(request), errors, true),
            Is.False);
        Assert.That(errors.SelectMany(x => x.MemberNames), Is.EquivalentTo(new[] { "Link" }));
    }
}
