using Backend.Api.DTOs.Users;
using System.ComponentModel.DataAnnotations;
using NUnit.Framework;

namespace Tests.Api.DTOs.Users;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class UpdateProfileRequestTests
{
    [Test]
    public void AcceptsTrimmedMaximumLengths()
    {
        var request = new UpdateProfileRequest
        {
            Name = " " + new string('n', 150) + " ",
            Organization = " " + new string('d', 150) + " ",
            Status = "Student"
        };
        var errors = new List<ValidationResult>();
        Assert.That(Validator.TryValidateObject(request, new ValidationContext(request), errors, true), Is.True);
        Assert.That(errors, Is.Empty);
    }

    [TestCase(151, 150, "Name")]
    [TestCase(150, 151, "Organization")]
    public void RejectsExcessLength(int nameLength, int descriptionLength, string field)
    {
        var request = new UpdateProfileRequest
        {
            Name = new string('n', nameLength),
            Organization = new string('d', descriptionLength),
            Status = "Student"
        };
        var errors = request.Validate(new ValidationContext(request)).ToArray();
        Assert.That(errors.SelectMany(x => x.MemberNames), Is.EqualTo(new[] { field }));
        Assert.That(errors.Single().ErrorMessage, Is.EqualTo("Максимальная длина 150 символов"));
    }

    [Test]
    public void ReportsRequiredFields()
    {
        var request = new UpdateProfileRequest();
        var errors = new List<ValidationResult>();
        Assert.That(
            Validator.TryValidateObject(request, new ValidationContext(request), errors, true),
            Is.False);
        Assert.That(
            errors.SelectMany(x => x.MemberNames),
            Is.EquivalentTo(new[] { "Name", "Organization", "Status" }));
    }

}
