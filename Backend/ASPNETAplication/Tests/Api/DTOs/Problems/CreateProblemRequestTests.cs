using Backend.Api.DTOs.Problems;
using System.ComponentModel.DataAnnotations;
using NUnit.Framework;

namespace Tests.Api.DTOs.Problems;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class CreateProblemRequestTests
{
    [TestCase(2048, true)]
    [TestCase(2049, false)]
    public void ChecksLinkLengthAfterTrimming(int length, bool valid)
    {
        var request = new CreateProblemRequest
        {
            Link = " " + new string('x', length) + " ",
            TagsId = new[] { 1 },
            Rate = 0
        };
        var errors = new List<ValidationResult>();
        Assert.That(
            Validator.TryValidateObject(request, new ValidationContext(request), errors, true),
            Is.EqualTo(valid));
    }

    [TestCase(-1, 1, false)]
    [TestCase(0, 1, true)]
    [TestCase(1000, 10, true)]
    [TestCase(1001, 1, false)]
    [TestCase(1, 0, false)]
    [TestCase(1, 11, false)]
    public void ChecksRateAndTagCount(int rate, int tagCount, bool valid)
    {
        var request = new CreateProblemRequest
        {
            Link = "https://example.test",
            TagsId = Enumerable.Range(1, tagCount).ToArray(),
            Rate = rate
        };
        var errors = new List<ValidationResult>();
        Assert.That(
            Validator.TryValidateObject(request, new ValidationContext(request), errors, true),
            Is.EqualTo(valid));
    }

}
