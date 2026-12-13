using Backend.Api.DTOs.Pools;
using System.ComponentModel.DataAnnotations;
using NUnit.Framework;

namespace Tests.Api.DTOs.Pools;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class SavePoolRequestTests
{
    [Test]
    public void AcceptsEmptyPoolAndBoundaryLengths()
    {
        var request = new SavePoolRequest
        {
            Name = new string('n', 100),
            Description = new string('d', 1000),
            TagsId = Array.Empty<int>(),
            MyProblemsId = Array.Empty<int>()
        };
        var errors = new List<ValidationResult>();
        Assert.That(Validator.TryValidateObject(request, new ValidationContext(request), errors, true), Is.True);
    }

    [Test]
    public void RejectsInvalidIdsAndDuplicates()
    {
        var request = new SavePoolRequest
        {
            Name = new string('n', 101),
            Description = new string('d', 1001),
            TagsId = new[] { 0, 1, 1 },
            MyProblemsId = new[] { 0, 2, 2 }
        };
        var errors = request.Validate(new ValidationContext(request)).ToArray();
        Assert.That(
            errors.SelectMany(x => x.MemberNames),
            Is.EquivalentTo(new[]
            {
                "Name",
                "Description",
                "TagsId",
                "TagsId",
                "MyProblemsId",
                "MyProblemsId"
            }));
        Assert.That(
            errors.Select(x => x.ErrorMessage),
            Is.EquivalentTo(
                new[]
                {
                    "Максимальная длина 100 символов",
                    "Максимальная длина 1000 символов",
                    "Тег не найден",
                    "Теги не должны повторяться",
                    "Id задачи должен быть положительным числом",
                    "Задачи не могут повторяться"
                }));
    }

    [TestCase(10, true)]
    [TestCase(11, false)]
    public void RejectsMoreThanTenTags(int count, bool valid)
    {
        var request = new SavePoolRequest
        {
            Name = "N",
            Description = "",
            TagsId = Enumerable.Range(1, count).ToArray(),
            MyProblemsId = new[] { 1, 2 }
        };
        var errors = new List<ValidationResult>();
        Assert.That(
            Validator.TryValidateObject(request, new ValidationContext(request), errors, true),
            Is.EqualTo(valid));
    }

    [Test]
    public void RejectsMissingDescriptionWithExpectedMessage()
    {
        var request = new SavePoolRequest
        {
            Name = "Pool",
            Description = null!,
            TagsId = Array.Empty<int>(),
            MyProblemsId = Array.Empty<int>()
        };
        var errors = new List<ValidationResult>();

        var valid = Validator.TryValidateObject(request, new ValidationContext(request), errors, true);

        Assert.That(valid, Is.False);
        Assert.That(errors, Has.Count.EqualTo(1));
        Assert.That(errors[0].MemberNames, Is.EqualTo(new[] { "Description" }));
        Assert.That(errors[0].ErrorMessage, Is.EqualTo("Описание пула должно быть указано"));
    }
}
