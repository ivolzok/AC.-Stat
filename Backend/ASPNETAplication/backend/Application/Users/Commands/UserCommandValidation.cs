using System.Net.Mail;
using Backend.Application.Exceptions;
using Backend.Domain.Enums;
using System.Text.RegularExpressions;
using Backend.Domain.Entities.Users;

namespace Backend.Application.Users.Commands;

internal static class UserCommandValidation
{
    internal static string NormalizeEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new RequestException(RequestError.Validation, 
                "Email является обязательным полем", field: "email");

        email = email.Trim().ToLowerInvariant();

        if (!MailAddress.TryCreate(email, out var address) ||
            address.Address != email)
            throw new RequestException(RequestError.Validation, 
                "Неверный формат почты", field: "email");

        return email;
    }

    internal static void ValidatePassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new RequestException(RequestError.Validation, 
                "Пароль является обязательным полем", field: "password");
    }

    internal static void ValidateRegistrationPassword(string password)
    {
        ValidatePassword(password);

        if (password.Length < 8)
            throw new RequestException(RequestError.Validation, 
                "Пароль должен содержать не менее 8 символов", field: "password");
    }

    internal static void ValidateConfirmationCode(int code)
    {
        if (code < 1000000 || code > 9999999)
            throw new RequestException(RequestError.Validation, 
                "Некорректный формат кода", field: "code");
    }

    internal static void ValidateProfile(string name, string organization)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new RequestException(RequestError.Validation, 
                "Имя не может быть пустым", field: "name");

        if (name.Length > User.MaxLength)
            throw new RequestException(
                RequestError.Validation, 
                $"Имя не может быть длиннее {User.MaxLength} символов", field: "name");

        if (organization is null)
            throw new RequestException(RequestError.Validation, 
                "Поле организации обязательно", field: "organization");

        if (organization.Length > User.MaxLength)
            throw new RequestException(
                RequestError.Validation, 
                $"Организация не может быть длиннее {User.MaxLength} символов", field: "organization");
    }

    internal static UserStatusType ParseStatus(string status)
    {
        return status?.Trim().ToLowerInvariant() switch
        {
            "student" => UserStatusType.Student,
            "teacher" => UserStatusType.Teacher,

            _ => throw new RequestException(RequestError.Validation, 
                "Допустимые статусы: teacher, student", field: "status")
        };
    }
    
    internal static PlatformType ParsePlatform(string platform)
    {
        return platform?.Trim().ToLowerInvariant() switch
        {
            "timus" => PlatformType.Timus,
            "acmp" => PlatformType.Acmp,

            _ => throw new RequestException(RequestError.Validation, 
                "Допустимые платформы: timus, acmp", field: "platform")
        };
    }
    
    internal static string NormalizeAccountLink(PlatformType platform, string link)
    {
        if (string.IsNullOrWhiteSpace(link))
            throw new RequestException(RequestError.Validation, 
                "Неверная ссылка", field: "link");

        var pattern = platform switch
        {
            PlatformType.Timus =>
                @"\Ahttps://acm\.timus\.ru/author\.aspx\?id=(?<id>[1-9][0-9]*)\z",

            PlatformType.Acmp =>
                @"\Ahttps://acmp\.ru/(?:index\.asp)?\?main=user&id=(?<id>[1-9][0-9]*)\z",

            _ => throw new RequestException(RequestError.Validation, 
                "Недопустимая платформа", field: "platform")
        };

        var match = Regex.Match(link, pattern);

        if (!match.Success || !int.TryParse(match.Groups["id"].Value, out _))
            throw new RequestException(RequestError.Validation, 
                "Неверная ссылка", field: "link");

        return platform == PlatformType.Acmp
            ? $"https://acmp.ru/?main=user&id={match.Groups["id"].Value}"
            : link;
    }
}