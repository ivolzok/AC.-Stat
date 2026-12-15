using Backend.Api.DTOs.Contests;
using System.ComponentModel.DataAnnotations;
using NUnit.Framework;

namespace Tests.Api.DTOs.Contests;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class ContestPoolRequestTests
{
    [Test]
    public void AcceptsDistinctProblems()
    {
        var request = new ContestPoolRequest
        {
            Id = 1,
            Problems = new[]
            {
                new ContestProblemPointsRequest
                {
                    MyProblemId = 2,
                    Points = 1
                },
                new ContestProblemPointsRequest
                {
                    MyProblemId = 3,
                    Points = 100
                }
            }
        };
        var errors = new List<ValidationResult>();
        Assert.That(Validator.TryValidateObject(request, new ValidationContext(request), errors, true), Is.True);
    }

    [Test]
    public void RejectsDuplicateAndNullProblems()
    {
        var request = new ContestPoolRequest
        {
            Id = 1,
            Problems = new ContestProblemPointsRequest?[]
            {
                null,
                new()
                {
                    MyProblemId = 2,
                    Points = 1
                },
                new()
                {
                    MyProblemId = 2,
                    Points = 2
                },
                new()
                {
                    MyProblemId = 2,
                    Points = 3
                }
            }
        };
        var errors = request.Validate(new ValidationContext(request)).ToArray();
        Assert.That(
            errors.Select(x => x.ErrorMessage),
            Is.EquivalentTo(new[] { "Задача не может быть null", "Задачи не могут повторяться" }));
    }

    [Test]
    public void HandlesMissingArrayOrIds()
    {
        var request = new ContestPoolRequest();
        Assert.That(request.Validate(new ValidationContext(request)), Is.Empty);
        var withMissingIds = new ContestPoolRequest
        {
            Id = 1,
            Problems = new[]
            {
                new ContestProblemPointsRequest(),
                new ContestProblemPointsRequest()
            }
        };
        Assert.That(withMissingIds.Validate(new ValidationContext(withMissingIds)), Is.Empty);
    }

    [Test]
    public void RejectsEmptyPool()
    {
        var request = new ContestPoolRequest
        {
            Id = 1,
            Problems = Array.Empty<ContestProblemPointsRequest>()
        };
        var errors = new List<ValidationResult>();
        Assert.That(
            Validator.TryValidateObject(request, new ValidationContext(request), errors, true),
            Is.False);
        Assert.That(errors.SelectMany(x => x.MemberNames), Is.EqualTo(new[] { "Problems" }));
    }

    [TestCase(0)]
    public void RejectsNonPositivePoolId(int id)
    {
        var request = new ContestPoolRequest
        {
            Id = id,
            Problems = new[]
            {
                new ContestProblemPointsRequest
                {
                    MyProblemId = 2,
                    Points = 1
                }
            }
        };
        var errors = new List<ValidationResult>();

        var valid = Validator.TryValidateObject(request, new ValidationContext(request), errors, true);

        Assert.That(valid, Is.False);
        Assert.That(errors, Has.Count.EqualTo(1));
        Assert.That(errors[0].MemberNames, Is.EqualTo(new[] { "Id" }));
        Assert.That(errors[0].ErrorMessage, Is.EqualTo("Id пула должен быть положительным числом"));
    }
}
