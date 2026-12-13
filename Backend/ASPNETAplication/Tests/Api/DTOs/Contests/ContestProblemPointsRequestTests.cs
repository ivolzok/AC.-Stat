using Backend.Api.DTOs.Contests;
using System.ComponentModel.DataAnnotations;
using NUnit.Framework;

namespace Tests.Api.DTOs.Contests;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class ContestProblemPointsRequestTests
{
    [TestCase(null, false)]
    [TestCase(0, false)]
    [TestCase(1, true)]
    [TestCase(100, true)]
    [TestCase(101, false)]
    public void ValidatesPoints(int? value, bool valid)
    {
        var request = new ContestProblemPointsRequest
        {
            MyProblemId = 1,
            Points = value
        };
        var errors = new List<ValidationResult>();
        Assert.That(
            Validator.TryValidateObject(request, new ValidationContext(request), errors, true),
            Is.EqualTo(valid));
        if (!valid)
            Assert.That(errors.SelectMany(x => x.MemberNames), Does.Contain("Points"));
    }

    [TestCase(null, false)]
    [TestCase(0, false)]
    [TestCase(1, true)]
    public void ValidatesProblemId(int? id, bool valid)
    {
        var request = new ContestProblemPointsRequest
        {
            MyProblemId = id,
            Points = 1
        };
        var errors = new List<ValidationResult>();
        Assert.That(
            Validator.TryValidateObject(request, new ValidationContext(request), errors, true),
            Is.EqualTo(valid));
    }
}
