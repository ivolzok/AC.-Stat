using Backend.Application.Exceptions;
using Backend.Application.Problems.Commands;
using Backend.Domain.Entities.Problems;
using NUnit.Framework;

namespace Tests.Application.Problems.Commands;

[TestFixture]
internal sealed class ProblemCommandValidationTests
{
    [TestCase(null)]
    [TestCase("   ")]
    public void ValidateLinkRejectsEmptyLink(string? link)
    {
        RequestAssertions.Throws(
            () => ProblemCommandValidation.ValidateLink(link!),
            RequestError.Validation,
            "link");
    }

    [Test]
    public void ValidateLinkRejectsTooLongLink()
    {
        RequestAssertions.Throws(
            () => ProblemCommandValidation.ValidateLink(new string('a', Problem.MaxLinkLength + 1)),
            RequestError.Validation,
            "link");
    }

    [Test]
    public void ValidateLinkAcceptsMaximumLength()
    {
        Assert.DoesNotThrow(() => ProblemCommandValidation.ValidateLink(new string('a', Problem.MaxLinkLength)));
    }

    [TestCase(-1)]
    [TestCase(1001)]
    public void ValidateRateRejectsOutOfRangeValue(int rate)
    {
        RequestAssertions.Throws(
            () => ProblemCommandValidation.ValidateRate(rate),
            RequestError.Validation,
            "rate");
    }

    [TestCase(0)]
    [TestCase(1000)]
    public void ValidateRateAcceptsBoundaryValues(int rate)
    {
        Assert.DoesNotThrow(() => ProblemCommandValidation.ValidateRate(rate));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void ValidateTagsRejectsNull(bool requireAtLeastOne)
    {
        RequestAssertions.Throws(
            () => ProblemCommandValidation.ValidateTags(null!, requireAtLeastOne),
            RequestError.Validation,
            "tagsId");
    }

    [Test]
    public void ValidateTagsRejectsEmptyWhenRequired()
    {
        RequestAssertions.Throws(
            () => ProblemCommandValidation.ValidateTags([], requireAtLeastOne: true),
            RequestError.Validation,
            "tagsId");
    }

    [Test]
    public void ValidateTagsRejectsMoreThanTen()
    {
        RequestAssertions.Throws(
            () => ProblemCommandValidation.ValidateTags(Enumerable.Range(1, 11).ToArray(), false),
            RequestError.Validation,
            "tagsId");
    }

    [TestCase(0)]
    public void ValidateTagsRejectsNonPositiveId(int id)
    {
        RequestAssertions.Throws(
            () => ProblemCommandValidation.ValidateTags([1, id], false),
            RequestError.Validation,
            "tagsId");
    }

    [Test]
    public void ValidateTagsRejectsDuplicates()
    {
        RequestAssertions.Throws(
            () => ProblemCommandValidation.ValidateTags([1, 1], false),
            RequestError.Validation,
            "tagsId");
    }

    [Test]
    public void ValidateTagsAcceptsEmptyWhenOptional()
    {
        Assert.DoesNotThrow(() => ProblemCommandValidation.ValidateTags([], requireAtLeastOne: false));
    }

    [TestCase(1)]
    [TestCase(10)]
    public void ValidateTagsAcceptsValidRequiredTags(int count)
    {
        Assert.DoesNotThrow(() => ProblemCommandValidation.ValidateTags(
            Enumerable.Range(1, count).ToArray(),
            true));
    }
}
