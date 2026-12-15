using Backend.Application.Exceptions;
using Backend.Application.Pools.Commands;
using Backend.Domain.Entities.Pools;
using NUnit.Framework;

namespace Tests.Application.Pools.Commands;

[TestFixture]
internal sealed class PoolCommandValidationTests
{
    [TestCase(null)]
    [TestCase("   ")]
    public void ValidateDetailsRejectsEmptyName(string? name)
    {
        var exception = RequestAssertions.Throws(
            () => PoolCommandValidation.ValidateDetails(name!, ""),
            RequestError.Validation,
            "name");

        Assert.That(exception.Message, Is.EqualTo("Имя пула не может быть пустым"));
    }

    [Test]
    public void ValidateDetailsRejectsTooLongName()
    {
        RequestAssertions.Throws(
            () => PoolCommandValidation.ValidateDetails(new string('n', Pool.MaxNameLength + 1), ""),
            RequestError.Validation,
            "name");
    }

    [Test]
    public void ValidateDetailsRejectsNullDescription()
    {
        var exception = RequestAssertions.Throws(
            () => PoolCommandValidation.ValidateDetails("Name", null!),
            RequestError.Validation,
            "description");

        Assert.That(exception.Message, Is.EqualTo("Описание пула должно быть указано"));
    }

    [Test]
    public void ValidateDetailsRejectsTooLongDescription()
    {
        RequestAssertions.Throws(
            () => PoolCommandValidation.ValidateDetails("Name", new string('d', Pool.MaxDescriptionLength + 1)),
            RequestError.Validation,
            "description");
    }

    [Test]
    public void ValidateDetailsAcceptsMaximumLengths()
    {
        Assert.DoesNotThrow(() => PoolCommandValidation.ValidateDetails(
            new string('n', Pool.MaxNameLength),
            new string('d', Pool.MaxDescriptionLength)));
    }

    [Test]
    public void ValidateTagsRejectsNull()
    {
        RequestAssertions.Throws(
            () => PoolCommandValidation.ValidateTags(null!),
            RequestError.Validation,
            "tagsId");
    }

    [Test]
    public void ValidateTagsRejectsMoreThanTen()
    {
        RequestAssertions.Throws(
            () => PoolCommandValidation.ValidateTags(Enumerable.Range(1, 11).ToArray()),
            RequestError.Validation,
            "tagsId");
    }

    [TestCase(0)]
    public void ValidateTagsRejectsNonPositiveId(int id)
    {
        RequestAssertions.Throws(
            () => PoolCommandValidation.ValidateTags([1, id]),
            RequestError.Validation,
            "tagsId");
    }

    [Test]
    public void ValidateTagsRejectsDuplicates()
    {
        RequestAssertions.Throws(
            () => PoolCommandValidation.ValidateTags([1, 1]),
            RequestError.Validation,
            "tagsId");
    }

    [TestCase(0)]
    [TestCase(10)]
    public void ValidateTagsAcceptsEmptyAndMaximumCount(int count)
    {
        Assert.DoesNotThrow(() => PoolCommandValidation.ValidateTags(Enumerable.Range(1, count).ToArray()));
    }

    [Test]
    public void ValidateMyProblemsRejectsNull()
    {
        RequestAssertions.Throws(
            () => PoolCommandValidation.ValidateMyProblems(null!),
            RequestError.Validation,
            "myProblemsId");
    }

    [TestCase(0)]
    public void ValidateMyProblemsRejectsNonPositiveId(int id)
    {
        RequestAssertions.Throws(
            () => PoolCommandValidation.ValidateMyProblems([1, id]),
            RequestError.Validation,
            "myProblemsId");
    }

    [Test]
    public void ValidateMyProblemsRejectsDuplicates()
    {
        RequestAssertions.Throws(
            () => PoolCommandValidation.ValidateMyProblems([1, 1]),
            RequestError.Validation,
            "myProblemsId");
    }

    [TestCase(0)]
    [TestCase(25)]
    public void ValidateMyProblemsAcceptsEmptyAndMultipleDistinctIds(int count)
    {
        Assert.DoesNotThrow(() => PoolCommandValidation.ValidateMyProblems(Enumerable.Range(1, count).ToArray()));
    }
}
