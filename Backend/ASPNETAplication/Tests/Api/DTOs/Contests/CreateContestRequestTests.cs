using Backend.Api.DTOs.Contests;
using System.ComponentModel.DataAnnotations;
using NUnit.Framework;

namespace Tests.Api.DTOs.Contests;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class CreateContestRequestTests
{
    [Test]
    public void RequiresPool()
    {
        var request = new CreateContestRequest
        {
            Name = "N",
            Description = "",
            StartsAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
            EndsAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc).AddHours(1)
        };
        var errors = new List<ValidationResult>();
        Assert.That(
            Validator.TryValidateObject(request, new ValidationContext(request), errors, true),
            Is.False);
        Assert.That(errors.SelectMany(x => x.MemberNames), Is.EqualTo(new[] { "Pool" }));
    }
}
