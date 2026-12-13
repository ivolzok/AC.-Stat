using Backend.Api.DTOs.Contests;
using System.ComponentModel.DataAnnotations;
using NUnit.Framework;

namespace Tests.Api.DTOs.Contests;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class ContestDetailsRequestTests
{
    private static readonly DateTime Start = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    [Test]
    public void AcceptsExactBoundaries()
    {
        var request = new UpdateContestRequest
        {
            Name = " " + new string('n', 100),
            Description = new string('d', 1000) + " ",
            StartsAt = Start,
            EndsAt = Start.AddTicks(1)
        };
        var errors = new List<ValidationResult>();
        Assert.That(Validator.TryValidateObject(request, new ValidationContext(request), errors, true), Is.True);
    }

    [Test]
    public void RejectsTooLongFields()
    {
        var request = new UpdateContestRequest
        {
            Name = new string('n', 101),
            Description = new string('d', 1001),
            StartsAt = Start,
            EndsAt = Start.AddHours(1)
        };
        var errors = request.Validate(new ValidationContext(request)).ToArray();
        Assert.That(errors.SelectMany(x => x.MemberNames), Is.EquivalentTo(new[] { "Name", "Description" }));
        Assert.That(
            errors.Select(x => x.ErrorMessage),
            Is.EquivalentTo(new[] { "Максимальная длина 100 символов", "Максимальная длина 1000 символов" }));
    }

    [TestCase(DateTimeKind.Local, DateTimeKind.Utc, "StartsAt")]
    [TestCase(DateTimeKind.Utc, DateTimeKind.Unspecified, "EndsAt")]
    public void RejectsNonUtcDates(DateTimeKind startKind, DateTimeKind endKind, string field)
    {
        var request = new UpdateContestRequest
        {
            Name = "N",
            Description = "",
            StartsAt = DateTime.SpecifyKind(Start, startKind),
            EndsAt = DateTime.SpecifyKind(Start.AddHours(1), endKind)
        };
        var error = request.Validate(new ValidationContext(request)).Single();
        Assert.That(error.MemberNames, Is.EqualTo(new[] { field }));
        Assert.That(
            error.ErrorMessage,
            Is.EqualTo(
                string.Equals(field, "StartsAt", StringComparison.Ordinal)
                    ? "Дата начала должна быть указана в UTC (суффикс Z)"
                    : "Дата окончания должна быть указана в UTC (суффикс Z)"));
    }

    [TestCase(0)]
    public void RejectsNonIncreasingDates(int ticks)
    {
        var request = new UpdateContestRequest
        {
            Name = "N",
            Description = "",
            StartsAt = Start,
            EndsAt = Start.AddTicks(ticks)
        };
        var error = request.Validate(new ValidationContext(request)).Single();
        Assert.That(error.MemberNames, Is.EqualTo(new[] { "EndsAt" }));
        Assert.That(error.ErrorMessage, Is.EqualTo("Дата окончания должна быть позже даты начала"));
    }

}
