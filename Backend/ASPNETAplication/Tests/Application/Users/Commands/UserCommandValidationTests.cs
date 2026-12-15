using Backend.Application.Exceptions;
using Backend.Application.Users.Commands;
using Backend.Domain.Entities.Users;
using Backend.Domain.Enums;
using NUnit.Framework;

namespace Tests.Application.Users.Commands;

[TestFixture]
internal sealed class UserCommandValidationTests
{
    [TestCase(null)]
    [TestCase("person")]
    [TestCase("Person <person@example.com>")]
    public void NormalizeEmailRejectsInvalidEmail(string? email)
    {
        RequestAssertions.Throws(
            () => UserCommandValidation.NormalizeEmail(email!),
            RequestError.Validation,
            "email");
    }

    [Test]
    public void NormalizeEmailTrimsAndLowercases()
    {
        Assert.That(
            UserCommandValidation.NormalizeEmail(" Person@Example.COM "),
            Is.EqualTo("person@example.com"));
    }

    [TestCase(null)]
    [TestCase("   ")]
    public void ValidatePasswordRejectsEmpty(string? password)
    {
        RequestAssertions.Throws(
            () => UserCommandValidation.ValidatePassword(password!),
            RequestError.Validation,
            "password");
    }

    [Test]
    public void ValidatePasswordAcceptsNonEmptyExistingPassword()
    {
        Assert.DoesNotThrow(() => UserCommandValidation.ValidatePassword("a"));
    }

    [TestCase(null)]
    [TestCase("1234567")]
    public void ValidateRegistrationPasswordRejectsShortOrEmptyPassword(string? password)
    {
        RequestAssertions.Throws(
            () => UserCommandValidation.ValidateRegistrationPassword(password!),
            RequestError.Validation,
            "password");
    }

    [Test]
    public void ValidateRegistrationPasswordAcceptsEightCharacters()
    {
        Assert.DoesNotThrow(() => UserCommandValidation.ValidateRegistrationPassword("12345678"));
    }

    [TestCase(999999)]
    [TestCase(10000000)]
    public void ValidateConfirmationCodeRejectsOutsideSevenDigits(int code)
    {
        RequestAssertions.Throws(
            () => UserCommandValidation.ValidateConfirmationCode(code),
            RequestError.Validation,
            "code");
    }

    [TestCase(1000000)]
    [TestCase(9999999)]
    public void ValidateConfirmationCodeAcceptsBoundaryValues(int code)
    {
        Assert.DoesNotThrow(() => UserCommandValidation.ValidateConfirmationCode(code));
    }

    [TestCase(null)]
    [TestCase("   ")]
    public void ValidateProfileRejectsEmptyName(string? name)
    {
        RequestAssertions.Throws(
            () => UserCommandValidation.ValidateProfile(name!, ""),
            RequestError.Validation,
            "name");
    }

    [Test]
    public void ValidateProfileRejectsTooLongName()
    {
        RequestAssertions.Throws(
            () => UserCommandValidation.ValidateProfile(new string('n', User.MaxLength + 1), ""),
            RequestError.Validation,
            "name");
    }

    [Test]
    public void ValidateProfileRejectsNullOrganization()
    {
        RequestAssertions.Throws(
            () => UserCommandValidation.ValidateProfile("Name", null!),
            RequestError.Validation,
            "organization");
    }

    [Test]
    public void ValidateProfileRejectsTooLongOrganization()
    {
        RequestAssertions.Throws(
            () => UserCommandValidation.ValidateProfile("Name", new string('o', User.MaxLength + 1)),
            RequestError.Validation,
            "organization");
    }

    [Test]
    public void ValidateProfileAcceptsMaximumLengths()
    {
        Assert.DoesNotThrow(
            () => UserCommandValidation.ValidateProfile(
                new string('n', User.MaxLength),
                new string('o', User.MaxLength)));
    }

    [TestCase(" STUDENT ", UserStatusType.Student)]
    [TestCase("TeAcHeR", UserStatusType.Teacher)]
    public void ParseStatusNormalizesSupportedValues(string status, UserStatusType expected)
    {
        Assert.That(UserCommandValidation.ParseStatus(status), Is.EqualTo(expected));
    }

    [TestCase(null)]
    [TestCase("manager")]
    public void ParseStatusRejectsUnsupportedStatus(string? status)
    {
        RequestAssertions.Throws(
            () => UserCommandValidation.ParseStatus(status!),
            RequestError.Validation,
            "status");
    }

    [TestCase(" TIMUS ", PlatformType.Timus)]
    [TestCase("AcMp", PlatformType.Acmp)]
    public void ParsePlatformNormalizesSupportedValues(string platform, PlatformType expected)
    {
        Assert.That(UserCommandValidation.ParsePlatform(platform), Is.EqualTo(expected));
    }

    [TestCase(null)]
    [TestCase("codeforces")]
    public void ParsePlatformRejectsUnsupportedPlatform(string? platform)
    {
        RequestAssertions.Throws(
            () => UserCommandValidation.ParsePlatform(platform!),
            RequestError.Validation,
            "platform");
    }

    [TestCase(
        PlatformType.Timus,
        "https://acm.timus.ru/author.aspx?id=2147483647",
        "https://acm.timus.ru/author.aspx?id=2147483647")]
    [TestCase(PlatformType.Acmp, "https://acmp.ru/?main=user&id=123", "https://acmp.ru/?main=user&id=123")]
    [TestCase(
        PlatformType.Acmp,
        "https://acmp.ru/index.asp?main=user&id=123",
        "https://acmp.ru/?main=user&id=123")]
    public void NormalizeAccountLinkReturnsCanonicalUrl(PlatformType platform, string link, string expected)
    {
        var normalized = UserCommandValidation.NormalizeAccountLink(platform, link);

        Assert.That(normalized, Is.EqualTo(expected));
        Assert.That(UserCommandValidation.NormalizeAccountLink(platform, normalized), Is.EqualTo(expected));
    }

    [TestCase(PlatformType.Timus, null)]
    [TestCase(PlatformType.Timus, "http://acm.timus.ru/author.aspx?id=1")]
    [TestCase(PlatformType.Timus, "https://acm.timus.ru/author.aspx?id=0")]
    [TestCase(PlatformType.Timus, "https://acm.timus.ru/author.aspx?id=01")]
    [TestCase(PlatformType.Timus, "https://acm.timus.ru/author.aspx?id=2147483648")]
    [TestCase(PlatformType.Timus, "https://acm.timus.ru/author.aspx?id=1&locale=en")]
    [TestCase(PlatformType.Acmp, "https://acm.timus.ru/author.aspx?id=1")]
    [TestCase(PlatformType.Acmp, "https://acmp.ru/?main=user&id=abc")]
    [TestCase(PlatformType.Acmp, "https://acmp.ru/index.asp?main=user&id=2147483648")]
    [TestCase(PlatformType.Acmp, "https://acmp.ru/index.asp?main=user&id=123\n")]
    [TestCase(PlatformType.Acmp, "https://acmp.ru/index.asp?main=user&id=123#fragment")]
    public void NormalizeAccountLinkRejectsInvalidUrls(PlatformType platform, string? link)
    {
        var exception = RequestAssertions.Throws(
            () => UserCommandValidation.NormalizeAccountLink(platform, link!),
            RequestError.Validation,
            "link");

        Assert.That(exception.Message, Is.EqualTo("Неверная ссылка"));
    }

    [Test]
    public void NormalizeAccountLinkRejectsUnsupportedPlatform()
    {
        RequestAssertions.Throws(
            () => UserCommandValidation.NormalizeAccountLink((PlatformType)999, "https://example.com"),
            RequestError.Validation,
            "platform");
    }
}
