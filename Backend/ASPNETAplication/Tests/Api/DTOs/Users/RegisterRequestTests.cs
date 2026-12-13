using Backend.Api.DTOs.Users;
using System.ComponentModel.DataAnnotations;
using NUnit.Framework;

namespace Tests.Api.DTOs.Users;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class RegisterRequestTests
{
    [Test]
    public void AcceptsPopulatedFields()
    {
        var request = new RegisterRequest
        {
            Email = "user@example.test",
            Password = "password"
        };
        var errors = new List<ValidationResult>();
        Assert.That(Validator.TryValidateObject(request, new ValidationContext(request), errors, true), Is.True);
    }

    [Test]
    public void RejectsMissingFields()
    {
        var request = new RegisterRequest();
        var errors = new List<ValidationResult>();
        Assert.That(
            Validator.TryValidateObject(request, new ValidationContext(request), errors, true),
            Is.False);
        Assert.That(errors.SelectMany(x => x.MemberNames), Is.EquivalentTo(new[] { "Email", "Password" }));
    }

    [TestCase(7, false)]
    [TestCase(8, true)]
    public void ValidatesPasswordMinimumLength(int length, bool valid)
    {
        var request = new RegisterRequest
        {
            Email = "user@example.test",
            Password = new string('x', length)
        };
        var errors = new List<ValidationResult>();
        Assert.That(
            Validator.TryValidateObject(request, new ValidationContext(request), errors, true),
            Is.EqualTo(valid));
    }
}
