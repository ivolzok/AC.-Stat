using Backend.Api.DTOs.Problems;
using System.ComponentModel.DataAnnotations;
using NUnit.Framework;

namespace Tests.Api.DTOs.Problems;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class UpdateMyProblemRequestTests
{
    [TestCase(null, false)]
    [TestCase(-1, false)]
    [TestCase(0, true)]
    [TestCase(1000, true)]
    [TestCase(1001, false)]
    public void ValidatesRate(int? value, bool valid)
    {
        var request = new UpdateMyProblemRequest
        {
            TagsId = new[] { 1 },
            Rate = value
        };
        var errors = new List<ValidationResult>();
        Assert.That(
            Validator.TryValidateObject(request, new ValidationContext(request), errors, true),
            Is.EqualTo(valid));
        if (!valid)
            Assert.That(errors.SelectMany(x => x.MemberNames), Does.Contain("Rate"));
    }
}
