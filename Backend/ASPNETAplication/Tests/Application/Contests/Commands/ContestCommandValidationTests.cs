using Backend.Application.Contests.Commands;
using Backend.Application.Exceptions;
using Backend.Domain.Entities.Contests;
using NUnit.Framework;

namespace Tests.Application.Contests.Commands;

[TestFixture]
internal sealed class ContestCommandValidationTests
{
    [TestCase(null)]
    [TestCase("   ")]
    public void ValidateDetailsRejectsEmptyName(string? name)
    {
        RequestAssertions.Throws(
            () => ContestCommandValidation.ValidateDetails(name!, "", TestEntities.Start, TestEntities.End),
            RequestError.Validation,
            "name");
    }

    [Test]
    public void ValidateDetailsRejectsTooLongName()
    {
        RequestAssertions.Throws(
            () => ContestCommandValidation.ValidateDetails(
                new string('n', Contest.MaxNameLength + 1),
                "",
                TestEntities.Start,
                TestEntities.End),
            RequestError.Validation,
            "name");
    }

    [Test]
    public void ValidateDetailsRejectsNullDescription()
    {
        RequestAssertions.Throws(
            () => ContestCommandValidation.ValidateDetails("Name", null!, TestEntities.Start, TestEntities.End),
            RequestError.Validation,
            "description");
    }

    [Test]
    public void ValidateDetailsRejectsTooLongDescription()
    {
        RequestAssertions.Throws(
            () => ContestCommandValidation.ValidateDetails(
                "Name",
                new string('d', Contest.MaxDescriptionLength + 1),
                TestEntities.Start,
                TestEntities.End),
            RequestError.Validation,
            "description");
    }

    [Test]
    public void ValidateDetailsAcceptsMaximumLengths()
    {
        Assert.DoesNotThrow(() => ContestCommandValidation.ValidateDetails(
            new string('n', Contest.MaxNameLength),
            new string('d', Contest.MaxDescriptionLength),
            TestEntities.Start,
            TestEntities.End));
    }

    [TestCase(DateTimeKind.Local)]
    public void ValidateDetailsRejectsNonUtcDates(DateTimeKind kind)
    {
        var startsAt = DateTime.SpecifyKind(TestEntities.Start, kind);
        var endsAt = TestEntities.End;

        RequestAssertions.Throws(
            () => ContestCommandValidation.ValidateDetails("Name", "", startsAt, endsAt),
            RequestError.Validation,
            "startsAt");
    }

    [TestCase(DateTimeKind.Local)]
    public void ValidateDetailsRejectsNonUtcEnd(DateTimeKind kind)
    {
        RequestAssertions.Throws(
            () => ContestCommandValidation.ValidateDetails(
                "Name",
                "",
                TestEntities.Start,
                DateTime.SpecifyKind(TestEntities.End, kind)),
            RequestError.Validation,
            "endsAt");
    }

    [TestCase(0)]
    public void ValidateDetailsRejectsNonIncreasingDates(int offset)
    {
        RequestAssertions.Throws(
            () => ContestCommandValidation.ValidateDetails(
                "Name",
                "",
                TestEntities.Start,
                TestEntities.Start.AddMinutes(offset)),
            RequestError.Validation,
            "endsAt");
    }

    [TestCase(true)]
    [TestCase(false)]
    public void ValidateProblemsRejectsNullOrEmptyList(bool isNull)
    {
        RequestAssertions.Throws(
            () => ContestCommandValidation.ValidateProblems(isNull ? null! : []),
            RequestError.Validation,
            "pool.problems");
    }

    [Test]
    public void ValidateProblemsRejectsNullProblem()
    {
        RequestAssertions.Throws(
            () => ContestCommandValidation.ValidateProblems([null!]),
            RequestError.Validation,
            "pool.problems.myProblemId");
    }

    [TestCase(0)]
    public void ValidateProblemsRejectsNonPositiveId(int id)
    {
        RequestAssertions.Throws(
            () => ContestCommandValidation.ValidateProblems([new(id, 10)]),
            RequestError.Validation,
            "pool.problems.myProblemId");
    }

    [Test]
    public void ValidateProblemsRejectsDuplicateIds()
    {
        RequestAssertions.Throws(
            () => ContestCommandValidation.ValidateProblems([new(1, 10), new(1, 20)]),
            RequestError.Validation,
            "pool.problems");
    }

    [TestCase(0)]
    [TestCase(101)]
    public void ValidateProblemsRejectsOutOfRangePoints(int points)
    {
        RequestAssertions.Throws(
            () => ContestCommandValidation.ValidateProblems([new(1, points)]),
            RequestError.Validation,
            "pool.problems.points");
    }

    [Test]
    public void ValidateProblemsAcceptsBoundaryPointsAndDistinctIds()
    {
        Assert.DoesNotThrow(() => ContestCommandValidation.ValidateProblems([new(1, 1), new(2, 100)]));
    }
}