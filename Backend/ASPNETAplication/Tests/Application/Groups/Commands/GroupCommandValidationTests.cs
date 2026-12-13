using Backend.Application.Exceptions;
using Backend.Application.Groups.Commands;
using Backend.Domain.Entities.Groups;
using Backend.Domain.Enums;
using NUnit.Framework;

namespace Tests.Application.Groups.Commands;

[TestFixture]
internal sealed class GroupCommandValidationTests
{
    [TestCase(null)]
    [TestCase("   ")]
    public void ValidateDetailsRejectsEmptyName(string? name)
    {
        RequestAssertions.Throws(
            () => GroupCommandValidation.ValidateDetails(name!, ""),
            RequestError.Validation,
            "name");
    }

    [Test]
    public void ValidateDetailsRejectsTooLongName()
    {
        RequestAssertions.Throws(
            () => GroupCommandValidation.ValidateDetails(new string('n', Group.MaxNameLength + 1), ""),
            RequestError.Validation,
            "name");
    }

    [Test]
    public void ValidateDetailsRejectsNullDescription()
    {
        RequestAssertions.Throws(
            () => GroupCommandValidation.ValidateDetails("Name", null!),
            RequestError.Validation,
            "description");
    }

    [Test]
    public void ValidateDetailsRejectsTooLongDescription()
    {
        RequestAssertions.Throws(
            () => GroupCommandValidation.ValidateDetails(
                "Name",
                new string('d', Group.MaxDescriptionLength + 1)),
            RequestError.Validation,
            "description");
    }

    [Test]
    public void ValidateDetailsAcceptsMaximumLengths()
    {
        Assert.DoesNotThrow(() => GroupCommandValidation.ValidateDetails(
            new string('n', Group.MaxNameLength),
            new string('d', Group.MaxDescriptionLength)));
    }

    [TestCase(" STUDENT ", GroupRoleType.Student)]
    [TestCase("\tMaNaGeR\r\n", GroupRoleType.Manager)]
    public void ParseRoleReturnsMatchingRole(string role, GroupRoleType expected)
    {
        Assert.That(GroupCommandValidation.ParseRole(role), Is.EqualTo(expected));
    }

    [TestCase(null)]
    [TestCase("owner")]
    public void ParseRoleRejectsUnsupportedRole(string? role)
    {
        RequestAssertions.Throws(() => GroupCommandValidation.ParseRole(role!), RequestError.Validation, "role");
    }
}
