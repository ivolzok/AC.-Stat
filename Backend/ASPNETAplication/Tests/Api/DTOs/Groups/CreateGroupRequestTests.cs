using Backend.Api.DTOs.Groups;
using System.ComponentModel.DataAnnotations;
using NUnit.Framework;

namespace Tests.Api.DTOs.Groups;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class CreateGroupRequestTests
{
    [Test]
    public void AcceptsTrimmedMaximumLengths()
    {
        var request = new CreateGroupRequest
        {
            Name = " " + new string('n', 100) + " ",
            Description = " " + new string('d', 1000) + " "
        };
        var errors = new List<ValidationResult>();
        Assert.That(Validator.TryValidateObject(request, new ValidationContext(request), errors, true), Is.True);
        Assert.That(errors, Is.Empty);
    }

    [TestCase(101, 1000, "Name")]
    [TestCase(100, 1001, "Description")]
    public void RejectsExcessLength(int nameLength, int descriptionLength, string field)
    {
        var request = new CreateGroupRequest
        {
            Name = new string('n', nameLength),
            Description = new string('d', descriptionLength)
        };
        var errors = request.Validate(new ValidationContext(request)).ToArray();
        Assert.That(errors.SelectMany(x => x.MemberNames), Is.EqualTo(new[] { field }));
        Assert.That(
            errors.Single().ErrorMessage,
            Is.EqualTo(
                string.Equals(field, "Name", StringComparison.Ordinal)
                    ? "Максимальная длина 100 символов"
                    : "Максимальная длина 1000 символов"));
    }

    [Test]
    public void ReportsRequiredFields()
    {
        var request = new CreateGroupRequest();
        var errors = new List<ValidationResult>();
        Assert.That(
            Validator.TryValidateObject(request, new ValidationContext(request), errors, true),
            Is.False);
        Assert.That(errors.SelectMany(x => x.MemberNames), Is.EquivalentTo(new[] { "Name", "Description" }));
    }

}
