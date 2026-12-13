using Backend.Api.DTOs.Groups;
using System.ComponentModel.DataAnnotations;
using NUnit.Framework;

namespace Tests.Api.DTOs.Groups;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class CreateInvitationRequestTests
{
    [TestCase(null, false)]
    [TestCase(0, false)]
    [TestCase(1, true)]
    public void ValidatesMaxUses(int? value, bool valid)
    {
        var request = new CreateInvitationRequest
        {
            Role = "Student",
            MaxUses = value
        };
        var errors = new List<ValidationResult>();
        Assert.That(
            Validator.TryValidateObject(request, new ValidationContext(request), errors, true),
            Is.EqualTo(valid));
        if (!valid)
            Assert.That(errors.SelectMany(x => x.MemberNames), Does.Contain("MaxUses"));
    }
}
