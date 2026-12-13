using Backend.Api.DTOs.Users;
using System.ComponentModel.DataAnnotations;
using NUnit.Framework;

namespace Tests.Api.DTOs.Users;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class ConfirmRegistrationRequestTests
{
    [TestCase(null, false)]
    [TestCase(999999, false)]
    [TestCase(1000000, true)]
    [TestCase(9999999, true)]
    [TestCase(10000000, false)]
    public void ValidatesCode(int? value, bool valid)
    {
        var request = new ConfirmRegistrationRequest
        {
            Email = "user@example.test",
            Password = "password",
            Code = value
        };
        var errors = new List<ValidationResult>();
        Assert.That(
            Validator.TryValidateObject(request, new ValidationContext(request), errors, true),
            Is.EqualTo(valid));
        if (!valid)
            Assert.That(errors.SelectMany(x => x.MemberNames), Does.Contain("Code"));
    }
}
